using DaneshSchool.API.Security;
using DaneshSchool.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DaneshSchool.API.Controllers;

[ApiController, Route("api/analytics"), Authorize]
[PermissionAuthorize("analytics.view")]
public sealed class AnalyticsController(SchoolDbContext db) : ControllerBase
{
    [HttpGet("overview")]
    public async Task<IActionResult> Overview(CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var monthStart = new DateOnly(today.Year, today.Month, 1);
        var students = await db.Students.CountAsync(x => x.IsActive, ct);
        var teachers = await db.Teachers.CountAsync(x => x.IsActive, ct);
        var classes = await db.Classes.CountAsync(ct);
        var employees = await db.EmployeeProfiles.CountAsync(x => x.IsActive, ct);
        var gradeCount = await db.GradeRecords.CountAsync(ct);
        var gradeAverage = gradeCount == 0 ? 0 : await db.GradeRecords.AverageAsync(x => x.MaximumScore > 0 ? x.Score * 100m / x.MaximumScore : 0m, ct);
        var attendance = await db.AttendanceRecords.Where(x => x.AttendanceDate >= monthStart && x.AttendanceDate <= today).GroupBy(x => x.Status)
            .Select(g => new { status = g.Key, count = g.Count() }).ToListAsync(ct);
        var invoiceTotals = await db.FeeInvoices.Where(x => x.Status != "Cancelled").Select(x => new {
            x.Currency, Total = x.Lines.Sum(l => (decimal?)l.Amount) ?? 0m,
            Paid = x.Payments.Where(p => p.Status == "Confirmed").Sum(p => (decimal?)p.Amount) ?? 0m
        }).ToListAsync(ct);
        var finance = invoiceTotals.GroupBy(x => x.Currency).Select(g => new {
            currency = g.Key, invoiced = g.Sum(x => x.Total), received = g.Sum(x => x.Paid), outstanding = g.Sum(x => Math.Max(0, x.Total - x.Paid))
        }).ToList();
        return Ok(new { generatedAtUtc = DateTime.UtcNow, students, teachers, classes, employees, gradeAveragePercent = Math.Round(gradeAverage, 1), attendanceThisMonth = attendance, financeByCurrency = finance });
    }

    [HttpGet("academic")]
    public async Task<IActionResult> Academic(CancellationToken ct)
    {
        var rows = await db.GradeRecords.AsNoTracking().Where(x => x.MaximumScore > 0)
            .GroupBy(x => x.Course!.TitleEn)
            .Select(g => new { course = g.Key, averagePercent = g.Average(x => x.Score * 100m / x.MaximumScore), records = g.Count() })
            .OrderByDescending(x => x.records).Take(20).ToListAsync(ct);
        var atRisk = await db.GradeRecords.AsNoTracking().Where(x => x.MaximumScore > 0)
            .GroupBy(x => new { x.StudentId, x.Student!.StudentNumber, x.Student.FirstName, x.Student.LastName, x.Student.GradeLevel })
            .Select(g => new { g.Key.StudentId, g.Key.StudentNumber, studentName = g.Key.FirstName + " " + g.Key.LastName, gradeLevel = g.Key.GradeLevel,
                averagePercent = g.Average(x => x.Score * 100m / x.MaximumScore), assessments = g.Count() })
            .Where(x => x.averagePercent < 60).OrderBy(x => x.averagePercent).Take(30).ToListAsync(ct);
        return Ok(new { coursePerformance = rows.Select(x => new { x.course, averagePercent = Math.Round(x.averagePercent, 1), x.records }), studentsNeedingReview = atRisk.Select(x => new { x.StudentId, x.StudentNumber, x.studentName, x.gradeLevel, averagePercent = Math.Round(x.averagePercent, 1), x.assessments }) });
    }

    [HttpGet("attendance")]
    public async Task<IActionResult> Attendance(CancellationToken ct)
    {
        var since = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-29));
        var rows = await db.AttendanceRecords.AsNoTracking().Where(x => x.AttendanceDate >= since)
            .GroupBy(x => x.AttendanceDate)
            .Select(g => new { date = g.Key, total = g.Count(), absent = g.Count(x => x.Status == "Absent"), late = g.Count(x => x.Status == "Late"), present = g.Count(x => x.Status == "Present") })
            .OrderBy(x => x.date).ToListAsync(ct);
        return Ok(rows.Select(x => new { date = x.date.ToString("yyyy-MM-dd"), x.total, x.absent, x.late, x.present, absenceRate = x.total == 0 ? 0 : Math.Round(x.absent * 100m / x.total, 1) }));
    }

    [HttpGet("teachers")]
    public async Task<IActionResult> Teachers(CancellationToken ct)
    {
        var rows = await db.Teachers.AsNoTracking().Where(x => x.IsActive)
            .Select(t => new { teacher = t.FullName, subject = t.Subject, classes = db.Classes.Count(c => c.TeacherId == t.Id), students = db.Enrollments.Count(e => e.Class!.TeacherId == t.Id && e.Status == "Active") })
            .OrderByDescending(x => x.students).Take(50).ToListAsync(ct);
        return Ok(rows);
    }

    // This is a deterministic, explainable rules-based assistant, not a generative AI model.
    [HttpGet("assistant/insights")]
    public async Task<IActionResult> AssistantInsights(CancellationToken ct)
    {
        var insights = new List<object>();
        var gradeAverage = await db.GradeRecords.Where(x => x.MaximumScore > 0).Select(x => (decimal?)(x.Score * 100m / x.MaximumScore)).AverageAsync(ct) ?? 0m;
        if (gradeAverage < 65m) insights.Add(new { severity = "warning", category = "academic", title = "Academic performance needs review", detail = $"The overall recorded grade average is {gradeAverage:0.0}%. Review course-level results and offer targeted support.", evidence = "Average of recorded scores normalized to each assessment maximum." });
        var since = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-30));
        var attendance = await db.AttendanceRecords.Where(x => x.AttendanceDate >= since).GroupBy(x => x.Status).Select(g => new { status = g.Key, count = g.Count() }).ToListAsync(ct);
        var total = attendance.Sum(x => x.count); var absent = attendance.Where(x => x.status == "Absent").Sum(x => x.count);
        if (total > 0 && absent * 100m / total >= 10m) insights.Add(new { severity = "warning", category = "attendance", title = "Absence rate is elevated", detail = $"Absences represent {absent * 100m / total:0.0}% of attendance records in the last 30 days. Review repeated absences with the relevant families.", evidence = "Absent records divided by all student attendance records in the last 30 days." });
        var unpaid = await db.FeeInvoices.Where(x => x.Status != "Cancelled").Select(x => new { x.DueDate, Total = x.Lines.Sum(l => (decimal?)l.Amount) ?? 0m, Paid = x.Payments.Where(p => p.Status == "Confirmed").Sum(p => (decimal?)p.Amount) ?? 0m }).ToListAsync(ct);
        var overdueCount = unpaid.Count(x => x.DueDate < DateOnly.FromDateTime(DateTime.UtcNow) && x.Paid < x.Total);
        if (overdueCount > 0) insights.Add(new { severity = "info", category = "finance", title = "Overdue invoices require follow-up", detail = $"There are {overdueCount} overdue invoices with an outstanding balance. Review the finance report before contacting families.", evidence = "Non-cancelled invoices past due date with confirmed payments below invoice line total." });
        if (insights.Count == 0) insights.Add(new { severity = "success", category = "general", title = "No threshold-based alerts", detail = "No configured academic, attendance, or overdue-invoice threshold was triggered by the current data.", evidence = "Rules-based checks; this does not guarantee that all operational risks are absent." });
        return Ok(new { generatedAtUtc = DateTime.UtcNow, method = "RulesBased", disclaimer = "Decision support only. Verify source records and use professional judgment before taking action.", insights });
    }

    [HttpGet("learning-intelligence")]
    public async Task<IActionResult> LearningIntelligence(CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var attendanceSince = today.AddDays(-60);
        var students = await db.Students.AsNoTracking()
            .Where(s => s.IsActive)
            .OrderBy(s => s.LastName).ThenBy(s => s.FirstName)
            .Select(s => new { s.Id, s.StudentNumber, s.FirstName, s.LastName, s.GradeLevel })
            .Take(1000).ToListAsync(ct);

        var ids = students.Select(s => s.Id).ToArray();
        var gradeRows = await db.GradeRecords.AsNoTracking()
            .Where(g => ids.Contains(g.StudentId) && g.MaximumScore > 0)
            .GroupBy(g => g.StudentId)
            .Select(g => new { StudentId = g.Key, Average = g.Average(x => x.Score * 100m / x.MaximumScore), Count = g.Count() })
            .ToDictionaryAsync(x => x.StudentId, ct);
        var attendanceRows = await db.AttendanceRecords.AsNoTracking()
            .Where(a => ids.Contains(a.StudentId) && a.AttendanceDate >= attendanceSince)
            .GroupBy(a => a.StudentId)
            .Select(g => new { StudentId = g.Key, Total = g.Count(), Absent = g.Count(x => x.Status == "Absent"), Late = g.Count(x => x.Status == "Late") })
            .ToDictionaryAsync(x => x.StudentId, ct);

        var profiles = students.Select(student =>
        {
            gradeRows.TryGetValue(student.Id, out var grade);
            attendanceRows.TryGetValue(student.Id, out var attendance);
            var gradeAverage = grade?.Average;
            var attendanceTotal = attendance?.Total ?? 0;
            var absenceRate = attendanceTotal == 0 ? (decimal?)null : (attendance!.Absent * 100m / attendanceTotal);
            var academicComponent = gradeAverage.HasValue ? Math.Clamp((70m - gradeAverage.Value) / 70m, 0m, 1m) * 60m : 0m;
            var attendanceComponent = absenceRate.HasValue ? Math.Clamp((absenceRate.Value - 5m) / 35m, 0m, 1m) * 40m : 0m;
            var score = (int)Math.Round(academicComponent + attendanceComponent);
            var evidence = new List<string>();
            if (gradeAverage.HasValue && gradeAverage.Value < 60m) evidence.Add($"Recorded grade average is {gradeAverage.Value:0.0}% across {grade!.Count} assessments.");
            if (absenceRate.HasValue && absenceRate.Value >= 10m) evidence.Add($"Absence rate is {absenceRate.Value:0.0}% across {attendanceTotal} attendance records in the last 60 days.");
            if (!gradeAverage.HasValue) evidence.Add("No grade records are available; academic risk cannot be assessed.");
            if (attendanceTotal == 0) evidence.Add("No attendance records are available for the last 60 days.");
            var level = score >= 60 ? "High" : score >= 30 ? "Moderate" : "Low";
            return new
            {
                studentId = student.Id,
                studentNumber = student.StudentNumber,
                studentName = student.FirstName + " " + student.LastName,
                gradeLevel = student.GradeLevel,
                riskScore = score,
                riskLevel = level,
                averageGradePercent = gradeAverage.HasValue ? Math.Round(gradeAverage.Value, 1) : (decimal?)null,
                absenceRatePercent = absenceRate.HasValue ? Math.Round(absenceRate.Value, 1) : (decimal?)null,
                attendanceRecords = attendanceTotal,
                evidence,
                recommendedAction = score >= 60 ? "Arrange a supportive review with the student and relevant educator; verify source records." : score >= 30 ? "Monitor progress and consider targeted academic or attendance support." : "Continue routine monitoring; missing data should not be interpreted as positive performance."
            };
        }).OrderByDescending(x => x.riskScore).ThenBy(x => x.studentName).ToList();

        var monthlyEnrollments = await db.Enrollments.AsNoTracking()
            .Where(e => e.EnrollmentDate >= today.AddDays(-365))
            .GroupBy(e => new { e.EnrollmentDate.Year, e.EnrollmentDate.Month })
            .Select(g => new { g.Key.Year, g.Key.Month, Count = g.Count() })
            .OrderBy(x => x.Year).ThenBy(x => x.Month).ToListAsync(ct);
        var classCapacity = await db.Classes.AsNoTracking()
            .Select(c => new { c.Id, c.Name, c.Capacity, Enrolled = c.Enrollments.Count(e => e.Status == "Active") })
            .OrderBy(x => x.Name).Take(100).ToListAsync(ct);

        return Ok(new
        {
            generatedAtUtc = DateTime.UtcNow,
            method = "ExplainableRulesV1",
            disclaimer = "This is a transparent screening aid, not a validated predictive model or diagnosis. It must not be used for automated grading, discipline, admission, exclusion, or other high-impact decisions. Review evidence with qualified staff and the student/family.",
            thresholds = new { low = "0-29", moderate = "30-59", high = "60-100", gradeReviewBelowPercent = 60, absenceReviewAtPercent = 10, attendanceWindowDays = 60 },
            summary = new { studentsReviewed = profiles.Count, high = profiles.Count(x => x.riskLevel == "High"), moderate = profiles.Count(x => x.riskLevel == "Moderate"), low = profiles.Count(x => x.riskLevel == "Low"), insufficientData = profiles.Count(x => x.averageGradePercent == null || x.attendanceRecords == 0) },
            students = profiles,
            enrollmentTrend = monthlyEnrollments.Select(x => new { period = $"{x.Year:D4}-{x.Month:D2}", x.Count }),
            classCapacity = classCapacity.Select(x => new { x.Id, x.Name, x.Capacity, x.Enrolled, availableSeats = Math.Max(0, x.Capacity - x.Enrolled), utilizationPercent = x.Capacity <= 0 ? 0 : Math.Round(x.Enrolled * 100m / x.Capacity, 1) })
        });
    }

}
