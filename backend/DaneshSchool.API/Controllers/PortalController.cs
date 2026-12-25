using System.Security.Claims;
using DaneshSchool.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DaneshSchool.API.Controllers;

[ApiController, Route("api/portal"), Authorize]
public sealed class PortalController(SchoolDbContext db) : ControllerBase
{
    private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private string CurrentRole => User.FindFirstValue(ClaimTypes.Role) ?? "";

    [HttpGet("profile")]
    public IActionResult Profile() => Ok(new {
        userId = CurrentUserId,
        fullName = User.Identity?.Name,
        role = CurrentRole,
        language = User.FindFirstValue("preferred_language") ?? "fa"
    });

    [HttpGet("my-student")]
    [Authorize(Roles = "Student")]
    public async Task<IActionResult> MyStudent()
    {
        var student = await db.Students.AsNoTracking().Where(x => x.UserId == CurrentUserId && x.IsActive)
            .Select(x => new { x.Id, x.FirstName, x.LastName, x.StudentNumber, x.GradeLevel, x.BirthDate })
            .SingleOrDefaultAsync();
        return student is null ? NotFound() : Ok(student);
    }

    [HttpGet("my-students")]
    [Authorize(Roles = "Parent,Admin,Staff")]
    public async Task<IActionResult> MyStudents()
    {
        var q = db.Students.AsNoTracking().Where(x => x.IsActive);
        if (CurrentRole == "Parent") q = q.Where(x => x.Guardians.Any(g => g.UserId == CurrentUserId));
        return Ok(await q.Select(x => new { x.Id, x.FirstName, x.LastName, x.StudentNumber, x.GradeLevel }).ToListAsync());
    }

    [HttpGet("my-classes")]
    [Authorize(Roles = "Teacher,Admin,Staff")]
    public async Task<IActionResult> MyClasses()
    {
        IQueryable<DaneshSchool.Domain.Entities.SchoolClass> q = db.Classes.AsNoTracking().Include(x => x.Teacher);
        if (CurrentRole == "Teacher") q = q.Where(x => x.Teacher != null && x.Teacher.UserId == CurrentUserId);
        return Ok(await q.Select(x => new { x.Id, x.Name, x.GradeLevel, x.Capacity, teacher = x.Teacher!.FullName, enrolled = x.Enrollments.Count(e => e.Status == "Active") }).ToListAsync());
    }

    [HttpGet("students/{studentId:int}/grades")]
    public async Task<IActionResult> StudentGrades(int studentId)
    {
        if (!await CanViewStudent(studentId)) return Forbid();
        return Ok(await db.GradeRecords.AsNoTracking().Where(x => x.StudentId == studentId)
            .Select(x => new { x.Id, course = x.Course!.TitleFa, x.Score, x.MaximumScore, x.Term, x.CreatedAtUtc })
            .OrderByDescending(x => x.CreatedAtUtc).ToListAsync());
    }

    [HttpGet("students/{studentId:int}/attendance")]
    public async Task<IActionResult> StudentAttendance(int studentId)
    {
        if (!await CanViewStudent(studentId)) return Forbid();
        return Ok(await db.AttendanceRecords.AsNoTracking().Where(x => x.StudentId == studentId)
            .Select(x => new { x.Id, className = x.Class!.Name, x.AttendanceDate, x.Status, x.Note })
            .OrderByDescending(x => x.AttendanceDate).ToListAsync());
    }

    private async Task<bool> CanViewStudent(int studentId)
    {
        if (CurrentRole is "Admin" or "Staff") return await db.Students.AnyAsync(x => x.Id == studentId);
        if (CurrentRole == "Student") return await db.Students.AnyAsync(x => x.Id == studentId && x.UserId == CurrentUserId);
        if (CurrentRole == "Parent") return await db.StudentGuardians.AnyAsync(x => x.StudentId == studentId && x.UserId == CurrentUserId);
        if (CurrentRole == "Teacher") return await db.Enrollments.AnyAsync(x => x.StudentId == studentId && x.Class!.Teacher!.UserId == CurrentUserId);
        return false;
    }
}
