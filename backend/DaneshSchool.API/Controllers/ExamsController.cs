using DaneshSchool.API.Security;
using System.Security.Claims;
using DaneshSchool.Application.Contracts;
using DaneshSchool.Domain.Entities;
using DaneshSchool.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DaneshSchool.API.Controllers;

[ApiController, Route("api/exams")]
public sealed class ExamsController(SchoolDbContext db) : ControllerBase
{
    private int CurrentUserId => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

    [Authorize(Roles = "Admin,Staff,Teacher")]
    [PermissionAuthorize("exams.view")]
    [HttpGet("options")]
    public async Task<IActionResult> Options()
    {
        var classes = db.Classes.AsNoTracking().AsQueryable();
        if (User.IsInRole("Teacher")) classes = classes.Where(x => x.Teacher!.UserId == CurrentUserId);
        return Ok(new { courses = await db.Courses.AsNoTracking().OrderBy(x => x.TitleFa).Select(x => new { x.Id, x.TitleFa, x.TitleEn }).ToListAsync(), classes = await classes.OrderBy(x => x.Name).Select(x => new { x.Id, x.Name, x.GradeLevel }).ToListAsync() });
    }

    [Authorize(Roles = "Admin,Staff,Teacher")]
    [PermissionAuthorize("exams.view")]
    [HttpGet]
    public async Task<IActionResult> List()
    {
        var q = db.Exams.AsNoTracking().Include(x => x.Course).Include(x => x.Class).AsQueryable();
        if (User.IsInRole("Teacher")) q = q.Where(x => x.Class!.Teacher!.UserId == CurrentUserId);
        return Ok(await q.OrderByDescending(x => x.StartsAtUtc).Select(x => new { x.Id, x.TitleFa, x.TitleEn, course = x.Course!.TitleFa, className = x.Class!.Name, x.StartsAtUtc, x.EndsAtUtc, x.DurationMinutes, x.MaximumAttempts, x.MaximumScore, x.Status, questionCount = x.Questions.Count }).ToListAsync());
    }

    [PermissionAuthorize("exams.manage")]
    [HttpPost]
    public async Task<IActionResult> Create(CreateExamRequest dto)
    {
        if (string.IsNullOrWhiteSpace(dto.TitleFa) || string.IsNullOrWhiteSpace(dto.TitleEn) || dto.EndsAtUtc <= dto.StartsAtUtc || dto.DurationMinutes is < 1 or > 300 || dto.MaximumAttempts is < 1 or > 10 || dto.MaximumScore <= 0)
            return BadRequest(new { message = "اطلاعات آزمون معتبر نیست." });
        var cls = await db.Classes.Include(x => x.Teacher).SingleOrDefaultAsync(x => x.Id == dto.ClassId);
        if (cls is null || !await db.Courses.AnyAsync(x => x.Id == dto.CourseId)) return BadRequest(new { message = "کلاس یا درس انتخاب‌شده معتبر نیست." });
        if (User.IsInRole("Teacher") && cls.Teacher?.UserId != CurrentUserId) return Forbid();
        var exam = new Exam { TitleFa = dto.TitleFa.Trim(), TitleEn = dto.TitleEn.Trim(), Description = dto.Description, CourseId = dto.CourseId, ClassId = dto.ClassId, CreatedByUserId = CurrentUserId, StartsAtUtc = DateTime.SpecifyKind(dto.StartsAtUtc, DateTimeKind.Utc), EndsAtUtc = DateTime.SpecifyKind(dto.EndsAtUtc, DateTimeKind.Utc), DurationMinutes = dto.DurationMinutes, MaximumAttempts = dto.MaximumAttempts, MaximumScore = dto.MaximumScore };
        db.Exams.Add(exam); await db.SaveChangesAsync();
        return Ok(new { exam.Id, exam.Status });
    }

    [PermissionAuthorize("exams.manage")]
    [HttpPost("{examId:int}/questions")]
    public async Task<IActionResult> AddQuestion(int examId, CreateExamQuestionRequest dto)
    {
        var exam = await db.Exams.Include(x => x.Class).ThenInclude(x => x!.Teacher).Include(x => x.Questions).SingleOrDefaultAsync(x => x.Id == examId);
        if (exam is null) return NotFound();
        if (exam.Status != "Draft") return Conflict(new { message = "پس از انتشار، افزودن سؤال مجاز نیست." });
        if (User.IsInRole("Teacher") && exam.Class?.Teacher?.UserId != CurrentUserId) return Forbid();
        if (string.IsNullOrWhiteSpace(dto.TextFa) || string.IsNullOrWhiteSpace(dto.TextEn) || dto.Score <= 0 || dto.Options is null || !new[] { "SingleChoice", "Essay" }.Contains(dto.Type)) return BadRequest(new { message = "مشخصات سؤال معتبر نیست." });
        if (dto.Type == "SingleChoice" && (dto.Options.Count < 2 || dto.Options.Any(x => string.IsNullOrWhiteSpace(x.TextFa) || string.IsNullOrWhiteSpace(x.TextEn)) || dto.Options.Count(x => x.IsCorrect) != 1)) return BadRequest(new { message = "سؤال چهارگزینه‌ای باید حداقل دو گزینه و دقیقاً یک پاسخ صحیح داشته باشد." });
        if (dto.Type == "Essay" && dto.Options.Count != 0) return BadRequest(new { message = "سؤال تشریحی نباید گزینه داشته باشد." });
        var question = new ExamQuestion { ExamId = examId, TextFa = dto.TextFa.Trim(), TextEn = dto.TextEn.Trim(), Type = dto.Type, Score = dto.Score, SortOrder = dto.SortOrder, Options = dto.Options.Select(o => new ExamOption { TextFa = o.TextFa.Trim(), TextEn = o.TextEn.Trim(), IsCorrect = o.IsCorrect }).ToList() };
        db.ExamQuestions.Add(question); await db.SaveChangesAsync(); return Ok(new { question.Id });
    }

    [PermissionAuthorize("exams.manage")]
    [HttpPatch("{examId:int}/publish")]
    public async Task<IActionResult> Publish(int examId)
    {
        var exam = await db.Exams.Include(x => x.Class).ThenInclude(x => x!.Teacher).Include(x => x.Questions).ThenInclude(x => x.Options).SingleOrDefaultAsync(x => x.Id == examId);
        if (exam is null) return NotFound();
        if (User.IsInRole("Teacher") && exam.Class?.Teacher?.UserId != CurrentUserId) return Forbid();
        if (exam.Status != "Draft" || exam.Questions.Count == 0 || exam.Questions.Any(q => q.Type == "SingleChoice" && q.Options.Count(o => o.IsCorrect) != 1)) return BadRequest(new { message = "آزمون باید حداقل یک سؤال معتبر داشته باشد." });
        if (exam.Questions.Sum(q => q.Score) > exam.MaximumScore) return BadRequest(new { message = "مجموع نمره سؤالات از نمره کل آزمون بیشتر است." });
        exam.Status = "Published"; exam.UpdatedAtUtc = DateTime.UtcNow; await db.SaveChangesAsync(); return NoContent();
    }

    [Authorize(Roles = "Student")]
    [HttpGet("available")]
    public async Task<IActionResult> Available()
    {
        var student = await db.Students.SingleOrDefaultAsync(x => x.UserId == CurrentUserId && x.IsActive);
        if (student is null) return Ok(Array.Empty<object>());
        var now = DateTime.UtcNow;
        var exams = await db.Exams.AsNoTracking().Where(e => e.Status == "Published" && e.StartsAtUtc <= now && e.EndsAtUtc > now && e.Class!.Enrollments.Any(n => n.StudentId == student.Id && n.Status == "Active"))
            .Select(e => new { e.Id, e.TitleFa, e.TitleEn, course = e.Course!.TitleFa, e.StartsAtUtc, e.EndsAtUtc, e.DurationMinutes, e.MaximumAttempts, e.MaximumScore, attemptsUsed = e.Attempts.Count(a => a.StudentId == student.Id) }).ToListAsync();
        return Ok(exams.Where(x => x.attemptsUsed < x.MaximumAttempts));
    }

    [Authorize(Roles = "Student")]
    [HttpPost("{examId:int}/attempts")]
    public async Task<IActionResult> StartAttempt(int examId)
    {
        var student = await db.Students.SingleOrDefaultAsync(x => x.UserId == CurrentUserId && x.IsActive);
        if (student is null) return Forbid();
        var exam = await db.Exams.Include(x => x.Questions).ThenInclude(x => x.Options).SingleOrDefaultAsync(x => x.Id == examId && x.Status == "Published");
        var now = DateTime.UtcNow;
        if (exam is null || exam.StartsAtUtc > now || exam.EndsAtUtc <= now || !await db.Enrollments.AnyAsync(x => x.StudentId == student.Id && x.ClassId == exam.ClassId && x.Status == "Active")) return BadRequest(new { message = "این آزمون در حال حاضر برای شما قابل دسترسی نیست." });
        await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        var used = await db.ExamAttempts.CountAsync(x => x.ExamId == examId && x.StudentId == student.Id);
        if (used >= exam.MaximumAttempts) return Conflict(new { message = "تعداد دفعات مجاز شرکت در آزمون به پایان رسیده است." });
        var attempt = new ExamAttempt { ExamId = examId, StudentId = student.Id, StartedAtUtc = now, MaximumScore = exam.MaximumScore };
        db.ExamAttempts.Add(attempt); await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return Ok(new { attemptId = attempt.Id, expiresAtUtc = new[] { now.AddMinutes(exam.DurationMinutes), exam.EndsAtUtc }.Min(), exam = new { exam.TitleFa, exam.TitleEn, exam.DurationMinutes }, questions = exam.Questions.OrderBy(q => q.SortOrder).Select(q => new { q.Id, q.TextFa, q.TextEn, q.Type, q.Score, options = q.Options.Select(o => new { o.Id, o.TextFa, o.TextEn }) }) });
    }

    [Authorize(Roles = "Student")]
    [HttpPost("attempts/{attemptId:int}/submit")]
    public async Task<IActionResult> Submit(int attemptId, SubmitExamRequest dto)
    {
        var attempt = await db.ExamAttempts.Include(x => x.Exam).ThenInclude(x => x!.Questions).ThenInclude(x => x.Options).Include(x => x.Answers).SingleOrDefaultAsync(x => x.Id == attemptId && x.Student!.UserId == CurrentUserId);
        if (attempt is null) return NotFound();
        if (attempt.Status != "InProgress") return Conflict(new { message = "این پاسخ‌نامه قبلاً ارسال شده است." });
        var now = DateTime.UtcNow;
        if (now > attempt.StartedAtUtc.AddMinutes(attempt.Exam!.DurationMinutes) || now > attempt.Exam.EndsAtUtc) return BadRequest(new { message = "مهلت آزمون به پایان رسیده است." });
        if (dto.Answers.Select(x => x.QuestionId).Distinct().Count() != dto.Answers.Count) return BadRequest(new { message = "برای هر سؤال فقط یک پاسخ ارسال کنید." });
        if (dto.Answers.Any(x => attempt.Exam.Questions.All(q => q.Id != x.QuestionId))) return BadRequest(new { message = "شناسه سؤال نامعتبر است." });
        var submittedAnswers = dto.Answers.ToDictionary(x => x.QuestionId);
        decimal score = 0;
        foreach (var question in attempt.Exam.Questions)
        {
            submittedAnswers.TryGetValue(question.Id, out var submitted);
            var row = new ExamAnswer { AttemptId = attemptId, QuestionId = question.Id, TextAnswer = submitted?.TextAnswer?.Trim() };
            if (question.Type == "SingleChoice")
            {
                if (submitted?.SelectedOptionId is int selectedOptionId)
                {
                    var option = question.Options.SingleOrDefault(x => x.Id == selectedOptionId);
                    if (option is null) return BadRequest(new { message = "گزینه انتخاب‌شده معتبر نیست." });
                    row.SelectedOptionId = option.Id;
                    row.AwardedScore = option.IsCorrect ? question.Score : 0;
                }
                row.IsManuallyGraded = true;
                score += row.AwardedScore;
            }
            attempt.Answers.Add(row);
        }
        attempt.Score = score; attempt.Status = "Submitted"; attempt.SubmittedAtUtc = now; attempt.UpdatedAtUtc = now;
        await db.SaveChangesAsync();
        return Ok(new { attempt.Id, attempt.Status, attempt.Score, attempt.MaximumScore, pendingManualGrading = attempt.Exam.Questions.Count(q => q.Type == "Essay") });
    }

    [Authorize(Roles = "Admin,Staff,Teacher,Student,Parent")]
    [HttpGet("attempts/{attemptId:int}/result")]
    public async Task<IActionResult> Result(int attemptId)
    {
        var a = await db.ExamAttempts.AsNoTracking().Include(x => x.Exam).Include(x => x.Student).Include(x => x.Answers).ThenInclude(x => x.Question).SingleOrDefaultAsync(x => x.Id == attemptId);
        if (a is null) return NotFound();
        if (!await CanViewStudent(a.StudentId)) return Forbid();
        return Ok(new { a.Id, examTitle = a.Exam!.TitleFa, student = a.Student!.FirstName + " " + a.Student.LastName, a.Score, a.MaximumScore, a.Status, a.SubmittedAtUtc, answers = a.Answers.Select(x => new { question = x.Question!.TextFa, x.AwardedScore, maximumScore = x.Question.Score, x.IsManuallyGraded }) });
    }

    [Authorize(Roles = "Admin,Staff,Teacher")]
    [PermissionAuthorize("exams.view")]
    [HttpGet("{examId:int}/results")]
    public async Task<IActionResult> Results(int examId)
    {
        var exam = await db.Exams.Include(x => x.Class).ThenInclude(x => x!.Teacher).SingleOrDefaultAsync(x => x.Id == examId);
        if (exam is null) return NotFound();
        if (User.IsInRole("Teacher") && exam.Class?.Teacher?.UserId != CurrentUserId) return Forbid();
        return Ok(await db.ExamAttempts.AsNoTracking().Where(x => x.ExamId == examId).Include(x => x.Student).OrderByDescending(x => x.SubmittedAtUtc).Select(x => new { x.Id, student = x.Student!.FirstName + " " + x.Student.LastName, x.Student.StudentNumber, x.Score, x.MaximumScore, x.Status, x.SubmittedAtUtc, pendingManualGrading = x.Answers.Count(a => a.Question!.Type == "Essay" && !a.IsManuallyGraded) }).ToListAsync());
    }

    [Authorize(Roles = "Admin,Staff,Teacher")]
    [PermissionAuthorize("exams.view")]
    [HttpGet("attempts/{attemptId:int}/answers")]
    public async Task<IActionResult> AttemptAnswers(int attemptId)
    {
        var attempt = await db.ExamAttempts.AsNoTracking().Include(x => x.Exam).ThenInclude(x => x!.Class).ThenInclude(x => x!.Teacher).Include(x => x.Student).SingleOrDefaultAsync(x => x.Id == attemptId);
        if (attempt is null) return NotFound();
        if (User.IsInRole("Teacher") && attempt.Exam!.Class!.Teacher?.UserId != CurrentUserId) return Forbid();
        var answers = await db.ExamAnswers.AsNoTracking().Where(x => x.AttemptId == attemptId && x.Question!.Type == "Essay")
            .Select(x => new { x.Id, question = x.Question!.TextFa, x.TextAnswer, x.AwardedScore, maximumScore = x.Question.Score, x.IsManuallyGraded }).ToListAsync();
        return Ok(new { attempt.Id, student = attempt.Student!.FirstName + " " + attempt.Student.LastName, attempt.Score, attempt.MaximumScore, answers });
    }

    [PermissionAuthorize("exams.manage")]
    [HttpPatch("attempts/{attemptId:int}/answers/{answerId:int}/grade")]
    public async Task<IActionResult> GradeAnswer(int attemptId, int answerId, GradeExamAnswerRequest dto)
    {
        var answer = await db.ExamAnswers.Include(x => x.Question).Include(x => x.Attempt).ThenInclude(x => x!.Exam).ThenInclude(x => x!.Class).ThenInclude(x => x!.Teacher).SingleOrDefaultAsync(x => x.Id == answerId && x.AttemptId == attemptId);
        if (answer is null || answer.Question!.Type != "Essay") return NotFound();
        if (User.IsInRole("Teacher") && answer.Attempt!.Exam!.Class!.Teacher?.UserId != CurrentUserId) return Forbid();
        if (dto.AwardedScore < 0 || dto.AwardedScore > answer.Question.Score) return BadRequest(new { message = "نمره واردشده خارج از محدوده است." });
        answer.AwardedScore = dto.AwardedScore; answer.IsManuallyGraded = true;
        var attempt = answer.Attempt!; attempt.Score = await db.ExamAnswers.Where(x => x.AttemptId == attemptId && (x.Id != answerId)).SumAsync(x => x.AwardedScore) + dto.AwardedScore;
        attempt.UpdatedAtUtc = DateTime.UtcNow; await db.SaveChangesAsync(); return Ok(new { attempt.Score, attempt.MaximumScore });
    }

    private async Task<bool> CanViewStudent(int studentId)
    {
        if (User.IsInRole("Admin") || User.IsInRole("Staff")) return true;
        if (User.IsInRole("Student")) return await db.Students.AnyAsync(x => x.Id == studentId && x.UserId == CurrentUserId);
        if (User.IsInRole("Parent")) return await db.StudentGuardians.AnyAsync(x => x.StudentId == studentId && x.UserId == CurrentUserId);
        if (User.IsInRole("Teacher")) return await db.Enrollments.AnyAsync(x => x.StudentId == studentId && x.Class!.Teacher!.UserId == CurrentUserId);
        return false;
    }
}
