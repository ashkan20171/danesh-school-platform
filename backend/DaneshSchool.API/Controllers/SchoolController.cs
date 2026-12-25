using System.Security.Claims;
using DaneshSchool.Application.Contracts;
using DaneshSchool.Domain.Entities;
using DaneshSchool.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DaneshSchool.API.Controllers;

[ApiController, Route("api")]
public sealed class SchoolController(SchoolDbContext db) : ControllerBase
{
    [HttpGet("public/courses")]
    public async Task<IActionResult> PublicCourses() => Ok(await db.Courses.Where(x => x.IsPublished).OrderBy(x => x.Id).ToListAsync());

    [Authorize(Roles = "Admin,Staff")]
    [HttpGet("courses")]
    public async Task<IActionResult> Courses() => Ok(await db.Courses.AsNoTracking().OrderBy(x => x.Id).ToListAsync());

    [Authorize(Roles = "Admin")]
    [HttpPost("courses")]
    public async Task<IActionResult> CreateCourse(CreateCourseRequest dto)
    {
        if (string.IsNullOrWhiteSpace(dto.TitleFa) || string.IsNullOrWhiteSpace(dto.TitleEn))
            return BadRequest(new { message = "عنوان فارسی و انگلیسی الزامی است." });
        var item = new Course { TitleFa=dto.TitleFa.Trim(), TitleEn=dto.TitleEn.Trim(), DescriptionFa=dto.DescriptionFa, DescriptionEn=dto.DescriptionEn, GradeRange=dto.GradeRange.Trim(), IsPublished=dto.IsPublished };
        db.Courses.Add(item); await db.SaveChangesAsync(); return Created($"/api/courses/{item.Id}", item);
    }

    [Authorize(Roles = "Admin")]
    [HttpPut("courses/{id:int}")]
    public async Task<IActionResult> UpdateCourse(int id, CreateCourseRequest dto)
    {
        var item = await db.Courses.FindAsync(id); if (item is null) return NotFound();
        item.TitleFa=dto.TitleFa.Trim(); item.TitleEn=dto.TitleEn.Trim(); item.DescriptionFa=dto.DescriptionFa; item.DescriptionEn=dto.DescriptionEn; item.GradeRange=dto.GradeRange.Trim(); item.IsPublished=dto.IsPublished; item.UpdatedAtUtc=DateTime.UtcNow;
        await db.SaveChangesAsync(); return Ok(item);
    }

    [HttpGet("public/news")]
    public async Task<IActionResult> PublicNews() => Ok(await db.NewsArticles.Where(x => x.IsPublished).OrderByDescending(x => x.PublishedAtUtc).ToListAsync());

    [HttpPost("public/contact")]
    public async Task<IActionResult> Contact(ContactRequestDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.FullName) || string.IsNullOrWhiteSpace(dto.Email) || string.IsNullOrWhiteSpace(dto.Message))
            return BadRequest(new { message = "نام، ایمیل و پیام الزامی است." });
        if (dto.Message.Length > 4000) return BadRequest(new { message = "پیام بیش از حد طولانی است." });
        db.ContactRequests.Add(new ContactRequest { FullName=dto.FullName.Trim(), Email=dto.Email.Trim(), Phone=dto.Phone?.Trim(), Message=dto.Message.Trim() });
        await db.SaveChangesAsync();
        return Accepted(new { message = "درخواست شما ثبت شد." });
    }

    [Authorize(Roles = "Admin,Staff")]
    [HttpGet("dashboard/summary")]
    public async Task<IActionResult> Summary() => Ok(new {
        students = await db.Students.CountAsync(x => x.IsActive),
        teachers = await db.Teachers.CountAsync(x => x.IsActive),
        classes = await db.Classes.CountAsync(),
        courses = await db.Courses.CountAsync(),
        pendingContacts = await db.ContactRequests.CountAsync(x => x.Status == "New"),
        enrollments = await db.Enrollments.CountAsync(x => x.Status == "Active")
    });

    [Authorize(Roles = "Admin,Staff")]
    [HttpGet("students")]
    public async Task<IActionResult> Students([FromQuery] string? search, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        page = Math.Max(1, page); pageSize = Math.Clamp(pageSize, 1, 100);
        var q = db.Students.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search)) q = q.Where(x => x.FirstName.Contains(search) || x.LastName.Contains(search) || x.StudentNumber.Contains(search));
        var total = await q.CountAsync();
        return Ok(new { total, page, pageSize, items = await q.OrderBy(x => x.LastName).Skip((page-1)*pageSize).Take(pageSize).ToListAsync() });
    }

    [Authorize(Roles = "Admin,Staff")]
    [HttpPost("students")]
    public async Task<IActionResult> CreateStudent(CreateStudentRequest dto)
    {
        if (string.IsNullOrWhiteSpace(dto.FirstName) || string.IsNullOrWhiteSpace(dto.LastName) || string.IsNullOrWhiteSpace(dto.StudentNumber))
            return BadRequest(new { message = "نام، نام خانوادگی و شماره دانش‌آموزی الزامی است." });
        if (await db.Students.AnyAsync(x => x.StudentNumber == dto.StudentNumber)) return Conflict(new { message = "شماره دانش‌آموزی تکراری است." });
        var item = new Student { FirstName=dto.FirstName.Trim(), LastName=dto.LastName.Trim(), StudentNumber=dto.StudentNumber.Trim(), GradeLevel=dto.GradeLevel.Trim(), BirthDate=dto.BirthDate, ParentName=dto.ParentName, ParentPhone=dto.ParentPhone, Email=dto.Email };
        db.Students.Add(item); await db.SaveChangesAsync(); return Created($"/api/students/{item.Id}", item);
    }

    [Authorize(Roles = "Admin,Staff")]
    [HttpPut("students/{id:int}")]
    public async Task<IActionResult> UpdateStudent(int id, CreateStudentRequest dto)
    {
        var item = await db.Students.FindAsync(id); if (item is null) return NotFound();
        if (await db.Students.AnyAsync(x => x.Id != id && x.StudentNumber == dto.StudentNumber)) return Conflict(new { message = "شماره دانش‌آموزی تکراری است." });
        item.FirstName=dto.FirstName.Trim(); item.LastName=dto.LastName.Trim(); item.StudentNumber=dto.StudentNumber.Trim(); item.GradeLevel=dto.GradeLevel.Trim(); item.BirthDate=dto.BirthDate; item.ParentName=dto.ParentName; item.ParentPhone=dto.ParentPhone; item.Email=dto.Email; item.UpdatedAtUtc=DateTime.UtcNow;
        await db.SaveChangesAsync(); return Ok(item);
    }

    [Authorize(Roles = "Admin")]
    [HttpDelete("students/{id:int}")]
    public async Task<IActionResult> DeleteStudent(int id)
    {
        var item = await db.Students.FindAsync(id); if (item is null) return NotFound();
        item.IsActive=false; item.UpdatedAtUtc=DateTime.UtcNow; await db.SaveChangesAsync(); return NoContent();
    }

    [Authorize(Roles = "Admin,Staff")]
    [HttpGet("teachers")]
    public async Task<IActionResult> Teachers() => Ok(await db.Teachers.AsNoTracking().OrderBy(x => x.FullName).ToListAsync());

    [Authorize(Roles = "Admin")]
    [HttpPost("teachers")]
    public async Task<IActionResult> CreateTeacher(CreateTeacherRequest dto)
    {
        var item = new Teacher { FullName=dto.FullName.Trim(), Email=dto.Email.Trim(), Subject=dto.Subject.Trim(), Phone=dto.Phone, YearsOfExperience=Math.Max(0,dto.YearsOfExperience) };
        db.Teachers.Add(item); await db.SaveChangesAsync(); return Created($"/api/teachers/{item.Id}", item);
    }

    [Authorize(Roles = "Admin,Staff")]
    [HttpGet("classes")]
    public async Task<IActionResult> Classes() => Ok(await db.Classes.Include(x => x.Teacher).AsNoTracking().ToListAsync());

    [Authorize(Roles = "Admin")]
    [HttpPost("classes")]
    public async Task<IActionResult> CreateClass(CreateClassRequest dto)
    {
        if (dto.Capacity < 1 || dto.Capacity > 100) return BadRequest(new { message = "ظرفیت کلاس باید بین ۱ تا ۱۰۰ باشد." });
        if (dto.TeacherId.HasValue && !await db.Teachers.AnyAsync(x => x.Id == dto.TeacherId)) return BadRequest(new { message = "معلم انتخاب‌شده وجود ندارد." });
        var item = new SchoolClass { Name=dto.Name.Trim(), GradeLevel=dto.GradeLevel.Trim(), Capacity=dto.Capacity, TeacherId=dto.TeacherId };
        db.Classes.Add(item); await db.SaveChangesAsync(); return Created($"/api/classes/{item.Id}", item);
    }

    [Authorize(Roles = "Admin,Staff")]
    [HttpGet("enrollments")]
    public async Task<IActionResult> Enrollments() => Ok(await db.Enrollments.Include(x=>x.Student).Include(x=>x.Class).AsNoTracking().ToListAsync());

    [Authorize(Roles = "Admin,Staff")]
    [HttpPost("enrollments")]
    public async Task<IActionResult> Enroll(EnrollmentRequest dto)
    {
        var cls = await db.Classes.Include(x=>x.Enrollments).SingleOrDefaultAsync(x=>x.Id==dto.ClassId);
        if (cls is null || !await db.Students.AnyAsync(x=>x.Id==dto.StudentId && x.IsActive)) return BadRequest(new { message = "دانش‌آموز یا کلاس معتبر نیست." });
        if (cls.Enrollments.Count(x=>x.Status=="Active") >= cls.Capacity) return Conflict(new { message = "ظرفیت کلاس تکمیل است." });
        if (await db.Enrollments.AnyAsync(x=>x.StudentId==dto.StudentId && x.ClassId==dto.ClassId)) return Conflict(new { message = "این دانش‌آموز قبلاً در کلاس ثبت شده است." });
        var item = new Enrollment { StudentId=dto.StudentId, ClassId=dto.ClassId }; db.Enrollments.Add(item); await db.SaveChangesAsync(); return Created($"/api/enrollments/{item.Id}", item);
    }

    [Authorize(Roles = "Admin,Staff,Teacher")]
    [HttpPost("attendance")]
    public async Task<IActionResult> Attendance(AttendanceRequest dto)
    {
        if (User.IsInRole("Teacher"))
        {
            var teacherUserId = User.FindFirstValue(System.Security.Claims.ClaimTypes.NameIdentifier);
            if (!int.TryParse(teacherUserId, out var teacherId) ||
                !await db.Classes.AnyAsync(x => x.Id == dto.ClassId && x.Teacher != null && x.Teacher.UserId == teacherId))
                return Forbid();
        }
        if (!new[] {"Present","Absent","Late","Excused"}.Contains(dto.Status)) return BadRequest(new { message = "وضعیت حضور نامعتبر است." });
        if (!await db.Enrollments.AnyAsync(x=>x.StudentId==dto.StudentId && x.ClassId==dto.ClassId && x.Status=="Active")) return BadRequest(new { message = "دانش‌آموز عضو این کلاس نیست." });
        var record = await db.AttendanceRecords.SingleOrDefaultAsync(x=>x.StudentId==dto.StudentId && x.ClassId==dto.ClassId && x.AttendanceDate==dto.AttendanceDate);
        if (record is null) { record = new AttendanceRecord { StudentId=dto.StudentId, ClassId=dto.ClassId, AttendanceDate=dto.AttendanceDate }; db.AttendanceRecords.Add(record); }
        record.Status=dto.Status; record.Note=dto.Note; await db.SaveChangesAsync(); return Ok(record);
    }

    [Authorize(Roles = "Admin,Staff,Teacher")]
    [HttpPost("grades")]
    public async Task<IActionResult> Grade(GradeRequest dto)
    {
        if (User.IsInRole("Teacher"))
        {
            var teacherUserId = User.FindFirstValue(System.Security.Claims.ClaimTypes.NameIdentifier);
            if (!int.TryParse(teacherUserId, out var teacherId) ||
                !await db.Enrollments.AnyAsync(x => x.StudentId == dto.StudentId && x.Class!.Teacher!.UserId == teacherId))
                return Forbid();
        }
        if (dto.MaximumScore <= 0 || dto.Score < 0 || dto.Score > dto.MaximumScore) return BadRequest(new { message = "محدوده نمره معتبر نیست." });
        if (!await db.Students.AnyAsync(x=>x.Id==dto.StudentId) || !await db.Courses.AnyAsync(x=>x.Id==dto.CourseId)) return BadRequest(new { message = "دانش‌آموز یا درس معتبر نیست." });
        var item = new GradeRecord { StudentId=dto.StudentId, CourseId=dto.CourseId, Score=dto.Score, MaximumScore=dto.MaximumScore, Term=dto.Term, Note=dto.Note };
        db.GradeRecords.Add(item); await db.SaveChangesAsync(); return Created($"/api/grades/{item.Id}", item);
    }

    [Authorize(Roles = "Admin,Staff")]
    [HttpGet("contacts")]
    public async Task<IActionResult> Contacts() => Ok(await db.ContactRequests.OrderByDescending(x=>x.CreatedAtUtc).Take(200).ToListAsync());

    [Authorize(Roles = "Admin,Staff")]
    [HttpPatch("contacts/{id:int}/status")]
    public async Task<IActionResult> UpdateContactStatus(int id, [FromBody] string status)
    {
        if (!new[] {"New","InProgress","Resolved"}.Contains(status)) return BadRequest();
        var item = await db.ContactRequests.FindAsync(id); if (item is null) return NotFound();
        item.Status=status; item.UpdatedAtUtc=DateTime.UtcNow; await db.SaveChangesAsync(); return Ok(item);
    }

    [Authorize(Roles = "Admin")]
    [HttpPost("news")]
    public async Task<IActionResult> CreateNews(NewsRequest dto)
    {
        var slug = dto.Slug.Trim().ToLowerInvariant();
        if (slug.Length > 180) return BadRequest(new { message = "نشانی خبر نباید بیش از ۱۸۰ نویسه باشد." });
        if (await db.NewsArticles.AnyAsync(x=>x.Slug==slug)) return Conflict(new { message = "این نشانی قبلاً استفاده شده است." });
        var item = new NewsArticle { TitleFa=dto.TitleFa, TitleEn=dto.TitleEn, Slug=slug, SummaryFa=dto.SummaryFa, SummaryEn=dto.SummaryEn, BodyFa=dto.BodyFa, BodyEn=dto.BodyEn, IsPublished=dto.IsPublished, PublishedAtUtc=dto.IsPublished ? DateTime.UtcNow : null };
        db.NewsArticles.Add(item); await db.SaveChangesAsync(); return Created($"/api/news/{item.Id}", item);
    }
}
