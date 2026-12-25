using DaneshSchool.Application.Contracts;
using DaneshSchool.Domain.Entities;
using DaneshSchool.Infrastructure.Persistence;
using DaneshSchool.API.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DaneshSchool.API.Controllers;

[ApiController, Route("api/users"), Authorize]
public sealed class UsersController(SchoolDbContext db) : ControllerBase
{
    private readonly PasswordHasher<SchoolUser> hasher = new();

    [HttpGet, PermissionAuthorize("users.view")]
    public async Task<IActionResult> List([FromQuery] string? role, [FromQuery] string? search)
    {
        var query = db.Users.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(role)) query = query.Where(x => x.Role == role);
        if (!string.IsNullOrWhiteSpace(search)) query = query.Where(x => x.FullName.Contains(search) || x.Email.Contains(search));
        return Ok(await query.OrderBy(x => x.FullName).Select(x => new { x.Id, x.FullName, x.Email, x.Role, x.IsActive, x.PreferredLanguage, x.CreatedAtUtc }).Take(500).ToListAsync());
    }

    [HttpPost, PermissionAuthorize("users.create")]
    public async Task<IActionResult> Create(CreateUserRequest request)
    {
        var roles = new[] { "Admin", "Staff", "Teacher", "Student", "Parent" };
        if (!roles.Contains(request.Role)) return BadRequest(new { message = "نقش کاربری معتبر نیست." });
        if (string.IsNullOrWhiteSpace(request.FullName) || request.Password.Length < 12)
            return BadRequest(new { message = "نام الزامی است و گذرواژه باید حداقل ۱۲ نویسه داشته باشد." });
        var email = request.Email.Trim().ToLowerInvariant();
        if (await db.Users.AnyAsync(x => x.Email == email)) return Conflict(new { message = "ایمیل تکراری است." });
        var user = new SchoolUser { FullName=request.FullName.Trim(), Email=email, Role=request.Role, PreferredLanguage=request.PreferredLanguage == "en" ? "en" : "fa" };
        user.PasswordHash = hasher.HashPassword(user, request.Password);
        if (request.Role == "Student" || request.Role == "Parent")
        {
            if (request.RelatedStudentId is null) return BadRequest(new { message = "برای حساب دانش‌آموز یا والدین، شناسه دانش‌آموز مرتبط الزامی است." });
            var student = await db.Students.FindAsync(request.RelatedStudentId.Value);
            if (student is null) return NotFound(new { message = "دانش‌آموز مرتبط پیدا نشد." });
            if (request.Role == "Student" && student.UserId.HasValue) return Conflict(new { message = "این دانش‌آموز حساب کاربری دارد." });
            db.Users.Add(user);
            await db.SaveChangesAsync();
            if (request.Role == "Student") student.UserId = user.Id;
            else db.StudentGuardians.Add(new StudentGuardian { UserId = user.Id, StudentId = student.Id, Relationship = "Parent" });
        }
        else if (request.Role == "Teacher")
        {
            if (request.RelatedTeacherId is null) return BadRequest(new { message = "برای حساب معلم، شناسه پروفایل معلم الزامی است." });
            var teacher = await db.Teachers.FindAsync(request.RelatedTeacherId.Value);
            if (teacher is null) return NotFound(new { message = "پروفایل معلم پیدا نشد." });
            if (teacher.UserId.HasValue) return Conflict(new { message = "این معلم حساب کاربری دارد." });
            db.Users.Add(user);
            await db.SaveChangesAsync();
            teacher.UserId = user.Id;
        }
        else db.Users.Add(user);
        await db.SaveChangesAsync();
        return Created($"/api/users/{user.Id}", new { user.Id, user.FullName, user.Email, user.Role, user.IsActive });
    }

    [HttpPatch("{id:int}/status"), PermissionAuthorize("users.manage")]
    public async Task<IActionResult> SetStatus(int id, [FromBody] bool isActive)
    {
        var user = await db.Users.FindAsync(id); if (user is null) return NotFound();
        if (user.Id == int.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)!.Value) && !isActive)
            return BadRequest(new { message = "مدیر جاری نمی‌تواند حساب خودش را غیرفعال کند." });
        user.IsActive = isActive; user.UpdatedAtUtc = DateTime.UtcNow;
        if (!isActive)
        {
            var tokens = await db.RefreshTokens.Where(x => x.UserId == id && x.RevokedAtUtc == null).ToListAsync();
            foreach (var token in tokens) token.RevokedAtUtc = DateTime.UtcNow;
        }
        await db.SaveChangesAsync(); return NoContent();
    }

    [HttpPost("{userId:int}/link-student/{studentId:int}"), PermissionAuthorize("users.manage")]
    public async Task<IActionResult> LinkStudent(int userId, int studentId)
    {
        var user = await db.Users.FindAsync(userId); var student = await db.Students.FindAsync(studentId);
        if (user is null || student is null) return NotFound();
        if (user.Role != "Student") return BadRequest(new { message = "حساب باید نقش Student داشته باشد." });
        if (student.UserId.HasValue && student.UserId != userId) return Conflict(new { message = "دانش‌آموز به حساب دیگری متصل است." });
        student.UserId = userId; await db.SaveChangesAsync(); return NoContent();
    }

    [HttpPost("{userId:int}/link-teacher/{teacherId:int}"), PermissionAuthorize("users.manage")]
    public async Task<IActionResult> LinkTeacher(int userId, int teacherId)
    {
        var user = await db.Users.FindAsync(userId); var teacher = await db.Teachers.FindAsync(teacherId);
        if (user is null || teacher is null) return NotFound();
        if (user.Role != "Teacher") return BadRequest(new { message = "حساب باید نقش Teacher داشته باشد." });
        if (teacher.UserId.HasValue && teacher.UserId != userId) return Conflict(new { message = "معلم به حساب دیگری متصل است." });
        teacher.UserId = userId; await db.SaveChangesAsync(); return NoContent();
    }

    [HttpPost("{userId:int}/guardians/{studentId:int}"), PermissionAuthorize("users.manage")]
    public async Task<IActionResult> LinkGuardian(int userId, int studentId, [FromQuery] string relationship = "Parent")
    {
        var user = await db.Users.FindAsync(userId); var student = await db.Students.FindAsync(studentId);
        if (user is null || student is null) return NotFound();
        if (user.Role != "Parent") return BadRequest(new { message = "حساب باید نقش Parent داشته باشد." });
        if (await db.StudentGuardians.AnyAsync(x => x.UserId == userId && x.StudentId == studentId)) return Conflict(new { message = "این ارتباط قبلاً ثبت شده است." });
        db.StudentGuardians.Add(new StudentGuardian { UserId=userId, StudentId=studentId, Relationship=relationship });
        await db.SaveChangesAsync(); return NoContent();
    }
}
