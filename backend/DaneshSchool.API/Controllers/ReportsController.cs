using System.Data;
using System.Security.Claims;
using DaneshSchool.API.Security;
using DaneshSchool.API.Services;
using DaneshSchool.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Stimulsoft.Report;
using Stimulsoft.Report.React;

namespace DaneshSchool.API.Controllers;

[ApiController, Route("api/reports/{reportKey}/{action}")]
[PermissionAuthorize("reports.view")]
public sealed class ReportsController(
    SchoolDbContext db,
    ReportSessionStore sessions,
    ReportFactory factory) : Controller
{
    private static readonly HashSet<string> AllowedReports = new(StringComparer.OrdinalIgnoreCase)
    { "students", "attendance", "grades", "enrollments", "exam-results", "fees", "transport", "library", "inventory", "calendar", "hr-employees", "hr-attendance", "hr-leave", "payroll", "analytics-academic", "analytics-attendance", "analytics-finance", "analytics-staff", "ai-usage", "learning-intelligence" };

    [HttpPost]
    public IActionResult InitViewer()
    {
        if (!TrySetSessionPrincipal()) return Unauthorized();
        if (!AllowedReports.Contains((string?)RouteData.Values["reportKey"] ?? "")) return NotFound();
        var request = StiReactViewer.GetRequestParams(this);
        var options = new StiReactViewerOptions();
        options.Actions.GetReport = nameof(GetReport);
        options.Actions.ViewerEvent = nameof(ViewerEvent);
        options.Appearance.ScrollbarsMode = true;
        options.Toolbar.ShowPinToolbarButton = false;
        return StiReactViewer.ViewerDataResult(request, options);
    }

    [HttpPost]
    public async Task<IActionResult> GetReport()
    {
        if (!TrySetSessionPrincipal()) return Unauthorized();
        var key = ((string?)RouteData.Values["reportKey"] ?? "").ToLowerInvariant();
        if (!AllowedReports.Contains(key)) return NotFound();
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var role = User.FindFirstValue(ClaimTypes.Role);
        if (!int.TryParse(userId, out var uid) || role is null) return Unauthorized();

        var students = await ScopedStudents(uid, role);
        var studentIds = students.Select(x => x.Id).ToArray();
        DataTable data;
        string title;
        IReadOnlyList<(string Caption, string Field, double Width)> columns;

        switch (key)
        {
            case "students":
                title = "Student Directory / فهرست دانش‌آموزان";
                data = Table("Students", ("StudentNumber", typeof(string)), ("FirstName", typeof(string)), ("LastName", typeof(string)), ("GradeLevel", typeof(string)), ("Email", typeof(string)));
                foreach (var s in students) data.Rows.Add(s.StudentNumber, s.FirstName, s.LastName, s.GradeLevel, s.Email ?? "");
                columns = [("Student No.", "StudentNumber", 1.8), ("First name", "FirstName", 2.0), ("Last name", "LastName", 2.0), ("Grade", "GradeLevel", 2.0), ("Email", "Email", 2.4)];
                break;

            case "attendance":
                title = "Attendance Report / گزارش حضور و غیاب";
                var attendance = await db.AttendanceRecords.AsNoTracking().Where(x => studentIds.Contains(x.StudentId))
                    .Select(x => new { x.AttendanceDate, x.Status, StudentNumber = x.Student!.StudentNumber, StudentName = x.Student.FirstName + " " + x.Student.LastName, ClassName = x.Class!.Name })
                    .OrderByDescending(x => x.AttendanceDate).Take(5000).ToListAsync();
                data = Table("Attendance", ("AttendanceDate", typeof(string)), ("StudentNumber", typeof(string)), ("StudentName", typeof(string)), ("ClassName", typeof(string)), ("Status", typeof(string)));
                foreach (var a in attendance) data.Rows.Add(a.AttendanceDate.ToString("yyyy-MM-dd"), a.StudentNumber, a.StudentName, a.ClassName, a.Status);
                columns = [("Date", "AttendanceDate", 1.5), ("Student No.", "StudentNumber", 1.7), ("Student", "StudentName", 2.5), ("Class", "ClassName", 2.2), ("Status", "Status", 1.5)];
                break;

            case "grades":
                title = "Academic Results / گزارش نمرات";
                var grades = await db.GradeRecords.AsNoTracking().Where(x => studentIds.Contains(x.StudentId))
                    .Select(x => new { StudentNumber = x.Student!.StudentNumber, StudentName = x.Student.FirstName + " " + x.Student.LastName, Course = x.Course!.TitleEn, x.Score, x.MaximumScore, x.Term })
                    .OrderBy(x => x.StudentName).Take(5000).ToListAsync();
                data = Table("Grades", ("StudentNumber", typeof(string)), ("StudentName", typeof(string)), ("Course", typeof(string)), ("Score", typeof(string)), ("MaximumScore", typeof(string)), ("Term", typeof(string)));
                foreach (var g in grades) data.Rows.Add(g.StudentNumber, g.StudentName, g.Course, g.Score.ToString("0.##"), g.MaximumScore.ToString("0.##"), g.Term ?? "");
                columns = [("Student No.", "StudentNumber", 1.6), ("Student", "StudentName", 2.2), ("Course", "Course", 2.4), ("Score", "Score", 1.0), ("Max", "MaximumScore", 1.0), ("Term", "Term", 1.2)];
                break;

            case "exam-results":
                title = "Exam Results / نتایج آزمون‌ها";
                var examResults = await db.ExamAttempts.AsNoTracking().Where(x => studentIds.Contains(x.StudentId) && x.Status == "Submitted")
                    .Select(x => new { Exam = x.Exam!.TitleEn, StudentNumber = x.Student!.StudentNumber, StudentName = x.Student.FirstName + " " + x.Student.LastName, x.Score, x.MaximumScore, x.SubmittedAtUtc, x.Status })
                    .OrderByDescending(x => x.SubmittedAtUtc).Take(5000).ToListAsync();
                data = Table("ExamResults", ("Exam", typeof(string)), ("StudentNumber", typeof(string)), ("StudentName", typeof(string)), ("Score", typeof(string)), ("MaximumScore", typeof(string)), ("SubmittedAt", typeof(string)), ("Status", typeof(string)));
                foreach (var r in examResults) data.Rows.Add(r.Exam, r.StudentNumber, r.StudentName, r.Score.ToString("0.##"), r.MaximumScore.ToString("0.##"), r.SubmittedAtUtc?.ToString("yyyy-MM-dd HH:mm") ?? "", r.Status);
                columns = [("Exam", "Exam", 2.2), ("Student No.", "StudentNumber", 1.6), ("Student", "StudentName", 2.2), ("Score", "Score", 1.0), ("Max", "MaximumScore", 1.0), ("Submitted", "SubmittedAt", 2.0), ("Status", "Status", 1.2)];
                break;

            case "fees":
                title = "School Fees & Payments / گزارش شهریه و دریافت‌ها";
                var invoices = await db.FeeInvoices.AsNoTracking().Where(x => studentIds.Contains(x.StudentId) && x.Status != "Cancelled")
                    .Select(x => new { x.InvoiceNumber, StudentNumber = x.Student!.StudentNumber, StudentName = x.Student.FirstName + " " + x.Student.LastName, x.Currency, x.IssueDate, x.DueDate, x.Status, Total = x.Lines.Sum(l => (decimal?)l.Amount) ?? 0m, Paid = x.Payments.Where(p => p.Status == "Confirmed").Sum(p => (decimal?)p.Amount) ?? 0m })
                    .OrderByDescending(x => x.IssueDate).Take(5000).ToListAsync();
                data = Table("Fees", ("InvoiceNumber", typeof(string)), ("StudentNumber", typeof(string)), ("StudentName", typeof(string)), ("IssueDate", typeof(string)), ("DueDate", typeof(string)), ("Currency", typeof(string)), ("Total", typeof(string)), ("Paid", typeof(string)), ("Balance", typeof(string)), ("Status", typeof(string)));
                var today = DateOnly.FromDateTime(DateTime.UtcNow);
                foreach (var f in invoices)
                {
                    var displayStatus = f.Status == "Cancelled" ? "Cancelled" : f.Paid >= f.Total ? "Paid" : f.Paid > 0 ? "PartiallyPaid" : f.DueDate < today ? "Overdue" : "Issued";
                    data.Rows.Add(f.InvoiceNumber, f.StudentNumber, f.StudentName, f.IssueDate.ToString("yyyy-MM-dd"), f.DueDate.ToString("yyyy-MM-dd"), f.Currency, f.Total.ToString("0.##"), f.Paid.ToString("0.##"), Math.Max(0, f.Total - f.Paid).ToString("0.##"), displayStatus);
                }
                columns = [("Invoice", "InvoiceNumber", 1.3), ("Student No.", "StudentNumber", 1.1), ("Student", "StudentName", 1.6), ("Issued", "IssueDate", 0.9), ("Due", "DueDate", 0.9), ("Currency", "Currency", 0.6), ("Total", "Total", 0.9), ("Paid", "Paid", 0.9), ("Balance", "Balance", 0.9), ("Status", "Status", 1.0)];
                break;

            case "transport":
                title = "Student Transportation / گزارش سرویس مدارس";
                var transport = await db.StudentTransportAssignments.AsNoTracking()
                    .Where(x => studentIds.Contains(x.StudentId))
                    .Select(x => new { StudentNumber = x.Student!.StudentNumber, StudentName = x.Student.FirstName + " " + x.Student.LastName,
                        Route = x.Route!.Name, Stop = x.Stop!.Name, x.Stop.PickupTime, x.Route.DriverName, Plate = x.Route.Vehicle!.PlateNumber,
                        x.Direction, x.StartsOn, x.EndsOn, x.Status })
                    .OrderBy(x => x.Route).ThenBy(x => x.Stop).Take(5000).ToListAsync();
                data = Table("Transport", ("StudentNumber", typeof(string)), ("StudentName", typeof(string)), ("Route", typeof(string)), ("Stop", typeof(string)), ("PickupTime", typeof(string)), ("Driver", typeof(string)), ("Plate", typeof(string)), ("Direction", typeof(string)), ("StartsOn", typeof(string)), ("EndsOn", typeof(string)), ("Status", typeof(string)));
                foreach (var t in transport) data.Rows.Add(t.StudentNumber, t.StudentName, t.Route, t.Stop, t.PickupTime, t.DriverName, t.Plate, t.Direction, t.StartsOn.ToString("yyyy-MM-dd"), t.EndsOn?.ToString("yyyy-MM-dd") ?? "", t.Status);
                columns = [("Student No.", "StudentNumber", 1.2), ("Student", "StudentName", 1.8), ("Route", "Route", 1.4), ("Stop", "Stop", 1.4), ("Time", "PickupTime", 0.8), ("Driver", "Driver", 1.3), ("Plate", "Plate", 1.0), ("Direction", "Direction", 0.9), ("Start", "StartsOn", 1.0), ("End", "EndsOn", 1.0), ("Status", "Status", 0.8)];
                break;

            case "library":
                title = "Library Loans / گزارش کتابخانه و امانت";
                var loans = await db.BookLoans.AsNoTracking().Where(x => studentIds.Contains(x.StudentId))
                    .Select(x => new { Book = x.Book!.Title, StudentNumber = x.Student!.StudentNumber, StudentName = x.Student.FirstName + " " + x.Student.LastName, x.BorrowedOn, x.DueOn, x.ReturnedOn, x.Status })
                    .OrderByDescending(x => x.BorrowedOn).Take(5000).ToListAsync();
                data = Table("Library", ("Book", typeof(string)), ("StudentNumber", typeof(string)), ("StudentName", typeof(string)), ("BorrowedOn", typeof(string)), ("DueOn", typeof(string)), ("ReturnedOn", typeof(string)), ("Status", typeof(string)));
                foreach (var l in loans) data.Rows.Add(l.Book, l.StudentNumber, l.StudentName, l.BorrowedOn.ToString("yyyy-MM-dd"), l.DueOn.ToString("yyyy-MM-dd"), l.ReturnedOn?.ToString("yyyy-MM-dd") ?? "", l.Status);
                columns = [("Book", "Book", 2.4), ("Student No.", "StudentNumber", 1.4), ("Student", "StudentName", 2.0), ("Borrowed", "BorrowedOn", 1.1), ("Due", "DueOn", 1.1), ("Returned", "ReturnedOn", 1.1), ("Status", "Status", 1.0)];
                break;

            case "inventory":
                if (role is not ("Admin" or "Staff")) return Forbid();
                title = "School Inventory / گزارش موجودی انبار";
                var stock = await db.InventoryItems.AsNoTracking().Where(x => x.IsActive)
                    .Select(x => new { x.Sku, x.Name, x.Category, x.Unit, x.QuantityOnHand, x.ReorderLevel, x.UnitCost })
                    .OrderBy(x => x.Name).Take(5000).ToListAsync();
                data = Table("Inventory", ("Sku", typeof(string)), ("Name", typeof(string)), ("Category", typeof(string)), ("Unit", typeof(string)), ("Quantity", typeof(string)), ("ReorderLevel", typeof(string)), ("UnitCost", typeof(string)), ("StockValue", typeof(string)));
                foreach (var i in stock) data.Rows.Add(i.Sku, i.Name, i.Category, i.Unit, i.QuantityOnHand.ToString("0.###"), i.ReorderLevel.ToString("0.###"), i.UnitCost.ToString("0.00"), (i.QuantityOnHand * i.UnitCost).ToString("0.00"));
                columns = [("SKU", "Sku", 1.1), ("Item", "Name", 2.2), ("Category", "Category", 1.4), ("Unit", "Unit", 0.8), ("Quantity", "Quantity", 1.0), ("Reorder", "ReorderLevel", 1.0), ("Unit cost", "UnitCost", 1.0), ("Stock value", "StockValue", 1.2)];
                break;

            case "calendar":
                title = "School Calendar / تقویم آموزشی مدرسه";
                var events = await db.SchoolCalendarEvents.AsNoTracking()
                    .Where(x => x.IsPublished && (role == "Admin" || role == "Staff" || x.TargetRole == "All" || x.TargetRole == role))
                    .OrderBy(x => x.StartsAtUtc).Take(5000).ToListAsync();
                data = Table("Calendar", ("TitleFa", typeof(string)), ("TitleEn", typeof(string)), ("Category", typeof(string)), ("StartsAtUtc", typeof(string)), ("EndsAtUtc", typeof(string)), ("Location", typeof(string)), ("Audience", typeof(string)));
                foreach (var ev in events) data.Rows.Add(ev.TitleFa, ev.TitleEn, ev.Category, ev.StartsAtUtc.ToString("yyyy-MM-dd HH:mm"), ev.EndsAtUtc.ToString("yyyy-MM-dd HH:mm"), ev.Location ?? "", ev.TargetRole);
                columns = [("عنوان فارسی", "TitleFa", 2.0), ("English title", "TitleEn", 2.0), ("Category", "Category", 1.0), ("Starts", "StartsAtUtc", 1.4), ("Ends", "EndsAtUtc", 1.4), ("Location", "Location", 1.5), ("Audience", "Audience", 1.0)];
                break;

            case "analytics-academic":
            case "analytics-attendance":
            case "analytics-finance":
            case "analytics-staff":
                if (role is not ("Admin" or "Staff")) return Forbid();
                if (key == "analytics-academic")
                {
                    title = "Academic Performance Analytics / تحلیل عملکرد تحصیلی";
                    var rows = await db.GradeRecords.AsNoTracking().Where(x => x.MaximumScore > 0)
                        .GroupBy(x => x.Course!.TitleEn).Select(g => new { Course = g.Key, Average = g.Average(x => x.Score * 100m / x.MaximumScore), Count = g.Count() }).OrderBy(x => x.Course).Take(500).ToListAsync();
                    data = Table("AcademicAnalytics", ("Course", typeof(string)), ("AveragePercent", typeof(string)), ("Assessments", typeof(string)));
                    foreach (var row in rows) data.Rows.Add(row.Course, row.Average.ToString("0.0"), row.Count.ToString());
                    columns = [("Course", "Course", 4.0), ("Average %", "AveragePercent", 2.0), ("Assessments", "Assessments", 2.0)];
                }
                else if (key == "analytics-attendance")
                {
                    title = "Attendance Trend Analytics / تحلیل روند حضور و غیاب";
                    var rows = await db.AttendanceRecords.AsNoTracking().GroupBy(x => x.AttendanceDate).Select(g => new { Date = g.Key, Total = g.Count(), Absent = g.Count(x => x.Status == "Absent"), Late = g.Count(x => x.Status == "Late") }).OrderByDescending(x => x.Date).Take(180).ToListAsync();
                    data = Table("AttendanceAnalytics", ("Date", typeof(string)), ("Total", typeof(string)), ("Absent", typeof(string)), ("Late", typeof(string)), ("AbsenceRate", typeof(string)));
                    foreach (var row in rows) data.Rows.Add(row.Date.ToString("yyyy-MM-dd"), row.Total.ToString(), row.Absent.ToString(), row.Late.ToString(), (row.Total == 0 ? 0 : row.Absent * 100m / row.Total).ToString("0.0"));
                    columns = [("Date", "Date", 2.0), ("Total", "Total", 1.4), ("Absent", "Absent", 1.4), ("Late", "Late", 1.4), ("Absence %", "AbsenceRate", 1.8)];
                }
                else if (key == "analytics-finance")
                {
                    title = "Financial Analytics / تحلیل مالی";
                    var rows = await db.FeeInvoices.AsNoTracking().Where(x => x.Status != "Cancelled").Select(x => new { x.InvoiceNumber, x.Currency, DueDate = x.DueDate, Total = x.Lines.Sum(l => (decimal?)l.Amount) ?? 0m, Paid = x.Payments.Where(p => p.Status == "Confirmed").Sum(p => (decimal?)p.Amount) ?? 0m }).OrderByDescending(x => x.DueDate).Take(5000).ToListAsync();
                    data = Table("FinanceAnalytics", ("Invoice", typeof(string)), ("Currency", typeof(string)), ("DueDate", typeof(string)), ("Invoiced", typeof(string)), ("Received", typeof(string)), ("Outstanding", typeof(string)));
                    foreach (var row in rows) data.Rows.Add(row.InvoiceNumber, row.Currency, row.DueDate.ToString("yyyy-MM-dd"), row.Total.ToString("0.00"), row.Paid.ToString("0.00"), Math.Max(0, row.Total - row.Paid).ToString("0.00"));
                    columns = [("Invoice", "Invoice", 1.8), ("Currency", "Currency", 1.0), ("Due", "DueDate", 1.6), ("Invoiced", "Invoiced", 1.6), ("Received", "Received", 1.6), ("Outstanding", "Outstanding", 1.6)];
                }
                else
                {
                    title = "Teacher Workload / تحلیل ظرفیت آموزشی";
                    var rows = await db.Teachers.AsNoTracking().Where(x => x.IsActive).Select(t => new { Teacher = t.FullName, Subject = t.Subject, Classes = db.Classes.Count(c => c.TeacherId == t.Id), Students = db.Enrollments.Count(e => e.Class!.TeacherId == t.Id && e.Status == "Active") }).OrderByDescending(x => x.Students).Take(500).ToListAsync();
                    data = Table("StaffAnalytics", ("Teacher", typeof(string)), ("Subject", typeof(string)), ("Classes", typeof(string)), ("Students", typeof(string)));
                    foreach (var row in rows) data.Rows.Add(row.Teacher, row.Subject, row.Classes.ToString(), row.Students.ToString());
                    columns = [("Teacher", "Teacher", 2.8), ("Subject", "Subject", 2.2), ("Classes", "Classes", 1.5), ("Students", "Students", 1.5)];
                }
                break;

            case "hr-employees":
            case "hr-attendance":
            case "hr-leave":
            case "payroll":
                if (role is not ("Admin" or "Staff")) return Forbid();
                if (key == "hr-employees")
                {
                    title = "Employee Directory / فهرست کارکنان";
                    var employees = await db.EmployeeProfiles.AsNoTracking().Where(x => x.IsActive).Select(x => new { x.EmployeeNumber, Name = x.User!.FullName, x.Department, x.Position, x.HireDate, x.ContractType, x.MonthlyBaseSalary, x.Currency }).OrderBy(x => x.EmployeeNumber).Take(5000).ToListAsync();
                    data = Table("Employees", ("EmployeeNumber", typeof(string)), ("Name", typeof(string)), ("Department", typeof(string)), ("Position", typeof(string)), ("HireDate", typeof(string)), ("ContractType", typeof(string)), ("BaseSalary", typeof(string)), ("Currency", typeof(string)));
                    foreach (var e in employees) data.Rows.Add(e.EmployeeNumber, e.Name, e.Department, e.Position, e.HireDate.ToString("yyyy-MM-dd"), e.ContractType, e.MonthlyBaseSalary.ToString("0.00"), e.Currency);
                    columns = [("Employee No.", "EmployeeNumber", 1.2), ("Name", "Name", 1.8), ("Department", "Department", 1.4), ("Position", "Position", 1.4), ("Hire date", "HireDate", 1.0), ("Contract", "ContractType", 1.0), ("Base salary", "BaseSalary", 1.1), ("Currency", "Currency", 0.7)];
                }
                else if (key == "hr-attendance")
                {
                    title = "Staff Attendance / حضور و غیاب کارکنان";
                    var rows = await db.StaffAttendances.AsNoTracking().Include(x => x.Employee).ThenInclude(x => x!.User).OrderByDescending(x => x.AttendanceDate).Take(5000).ToListAsync();
                    data = Table("StaffAttendance", ("EmployeeNumber", typeof(string)), ("Employee", typeof(string)), ("Date", typeof(string)), ("CheckIn", typeof(string)), ("CheckOut", typeof(string)), ("Status", typeof(string)), ("Notes", typeof(string)));
                    foreach (var a in rows) data.Rows.Add(a.Employee!.EmployeeNumber, a.Employee.User!.FullName, a.AttendanceDate.ToString("yyyy-MM-dd"), a.CheckInUtc?.ToString("HH:mm") ?? "", a.CheckOutUtc?.ToString("HH:mm") ?? "", a.Status, a.Notes ?? "");
                    columns = [("Employee No.", "EmployeeNumber", 1.2), ("Employee", "Employee", 1.8), ("Date", "Date", 1.0), ("Check in", "CheckIn", 0.9), ("Check out", "CheckOut", 0.9), ("Status", "Status", 1.0), ("Notes", "Notes", 1.8)];
                }
                else if (key == "hr-leave")
                {
                    title = "Employee Leave / درخواست‌های مرخصی";
                    var rows = await db.EmployeeLeaveRequests.AsNoTracking().Include(x => x.Employee).ThenInclude(x => x!.User).OrderByDescending(x => x.CreatedAtUtc).Take(5000).ToListAsync();
                    data = Table("LeaveRequests", ("EmployeeNumber", typeof(string)), ("Employee", typeof(string)), ("Type", typeof(string)), ("StartsOn", typeof(string)), ("EndsOn", typeof(string)), ("Days", typeof(string)), ("Status", typeof(string)), ("Reason", typeof(string)));
                    foreach (var l in rows) data.Rows.Add(l.Employee!.EmployeeNumber, l.Employee.User!.FullName, l.LeaveType, l.StartsOn.ToString("yyyy-MM-dd"), l.EndsOn.ToString("yyyy-MM-dd"), l.RequestedDays.ToString("0.##"), l.Status, l.Reason);
                    columns = [("Employee No.", "EmployeeNumber", 1.2), ("Employee", "Employee", 1.7), ("Type", "Type", 0.9), ("Start", "StartsOn", 1.0), ("End", "EndsOn", 1.0), ("Days", "Days", 0.6), ("Status", "Status", 0.9), ("Reason", "Reason", 2.0)];
                }
                else
                {
                    title = "Payroll Report / گزارش حقوق و دستمزد";
                    var rows = await db.PayrollSlips.AsNoTracking().Include(x => x.Employee).ThenInclude(x => x!.User).Include(x => x.Period).OrderByDescending(x => x.Period!.Year).ThenByDescending(x => x.Period!.Month).Take(5000).ToListAsync();
                    data = Table("Payroll", ("Year", typeof(string)), ("Month", typeof(string)), ("EmployeeNumber", typeof(string)), ("Employee", typeof(string)), ("BaseSalary", typeof(string)), ("Allowances", typeof(string)), ("Deductions", typeof(string)), ("GrossPay", typeof(string)), ("NetPay", typeof(string)), ("Currency", typeof(string)), ("PaidAt", typeof(string)));
                    foreach (var p in rows) data.Rows.Add(p.Period!.Year.ToString(), p.Period.Month.ToString("00"), p.Employee!.EmployeeNumber, p.Employee.User!.FullName, p.BaseSalary.ToString("0.00"), p.Allowances.ToString("0.00"), p.Deductions.ToString("0.00"), p.GrossPay.ToString("0.00"), p.NetPay.ToString("0.00"), p.Currency, p.PaidAtUtc?.ToString("yyyy-MM-dd") ?? "");
                    columns = [("Year", "Year", 0.6), ("Month", "Month", 0.6), ("Employee No.", "EmployeeNumber", 1.1), ("Employee", "Employee", 1.6), ("Base", "BaseSalary", 0.9), ("Allowances", "Allowances", 0.9), ("Deductions", "Deductions", 0.9), ("Gross", "GrossPay", 0.9), ("Net", "NetPay", 0.9), ("Currency", "Currency", 0.7), ("Paid at", "PaidAt", 1.0)];
                }
                break;

            case "learning-intelligence":
                if (role is not ("Admin" or "Staff")) return Forbid();
                title = "Learning Intelligence Screening / هوشمندی یادگیری";
                var learningSince = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-60));
                var learningGrades = await db.GradeRecords.AsNoTracking().Where(x => studentIds.Contains(x.StudentId) && x.MaximumScore > 0)
                    .GroupBy(x => x.StudentId).Select(g => new { StudentId = g.Key, Average = g.Average(x => x.Score * 100m / x.MaximumScore), Count = g.Count() }).ToDictionaryAsync(x => x.StudentId);
                var learningAttendance = await db.AttendanceRecords.AsNoTracking().Where(x => studentIds.Contains(x.StudentId) && x.AttendanceDate >= learningSince)
                    .GroupBy(x => x.StudentId).Select(g => new { StudentId = g.Key, Total = g.Count(), Absent = g.Count(a => a.Status == "Absent") }).ToDictionaryAsync(x => x.StudentId);
                data = Table("LearningIntelligence", ("StudentNumber", typeof(string)), ("Student", typeof(string)), ("Grade", typeof(string)), ("AveragePercent", typeof(string)), ("AbsencePercent", typeof(string)), ("ScreeningScore", typeof(string)), ("ScreeningLevel", typeof(string)), ("Evidence", typeof(string)), ("SuggestedAction", typeof(string)));
                foreach (var student in students)
                {
                    learningGrades.TryGetValue(student.Id, out var grade);
                    learningAttendance.TryGetValue(student.Id, out var att);
                    decimal? avg = grade?.Average;
                    decimal? absence = att is null || att.Total == 0 ? null : att.Absent * 100m / att.Total;
                    var academicPart = avg.HasValue ? Math.Clamp((70m - avg.Value) / 70m, 0m, 1m) * 60m : 0m;
                    var attendancePart = absence.HasValue ? Math.Clamp((absence.Value - 5m) / 35m, 0m, 1m) * 40m : 0m;
                    var score = (int)Math.Round(academicPart + attendancePart);
                    var level = score >= 60 ? "High" : score >= 30 ? "Moderate" : "Low";
                    var evidence = string.Join(" | ", new[] { avg.HasValue ? $"Grade average {avg.Value:0.0}% ({grade!.Count} assessments)" : "No grade records", absence.HasValue ? $"Absence {absence.Value:0.0}% ({att!.Total} records / 60 days)" : "No recent attendance records" });
                    var action = score >= 60 ? "Supportive human review; verify source records" : score >= 30 ? "Monitor and consider targeted support" : "Routine monitoring; missing data is not positive evidence";
                    data.Rows.Add(student.StudentNumber, student.FirstName + " " + student.LastName, student.GradeLevel, avg?.ToString("0.0") ?? "N/A", absence?.ToString("0.0") ?? "N/A", score.ToString(), level, evidence, action);
                }
                columns = [("Student No.", "StudentNumber", 1.0), ("Student", "Student", 1.4), ("Grade", "Grade", 0.7), ("Average %", "AveragePercent", 0.8), ("Absence %", "AbsencePercent", 0.8), ("Score", "ScreeningScore", 0.6), ("Level", "ScreeningLevel", 0.8), ("Evidence", "Evidence", 2.4), ("Suggested action", "SuggestedAction", 2.0)];
                break;

            case "ai-usage":
                if (role is not ("Admin" or "Staff")) return Forbid();
                title = "AI Assistant Usage / گزارش استفاده از دستیار هوشمند";
                var aiUsage = await db.AiInteractions.AsNoTracking().Include(x => x.User).OrderByDescending(x => x.CreatedAtUtc).Take(5000).ToListAsync();
                data = Table("AiUsage", ("User", typeof(string)), ("Role", typeof(string)), ("Model", typeof(string)), ("PromptLength", typeof(string)), ("ResponseLength", typeof(string)), ("Status", typeof(string)), ("CreatedAtUtc", typeof(string)));
                foreach (var item in aiUsage) data.Rows.Add(item.User?.FullName ?? "", item.Role, item.Model, item.PromptLength.ToString(), item.ResponseLength.ToString(), item.Status, item.CreatedAtUtc.ToString("yyyy-MM-dd HH:mm 'UTC'"));
                columns = [("User", "User", 1.8), ("Role", "Role", 0.9), ("Model", "Model", 1.8), ("Prompt chars", "PromptLength", 1.0), ("Answer chars", "ResponseLength", 1.0), ("Status", "Status", 1.0), ("Created (UTC)", "CreatedAtUtc", 1.8)];
                break;

            default:
                title = "Class Enrollments / ثبت‌نام کلاس‌ها";
                var enrollments = await db.Enrollments.AsNoTracking().Where(x => studentIds.Contains(x.StudentId))
                    .Select(x => new { StudentNumber = x.Student!.StudentNumber, StudentName = x.Student.FirstName + " " + x.Student.LastName, ClassName = x.Class!.Name, x.Status, x.EnrollmentDate })
                    .OrderBy(x => x.ClassName).Take(5000).ToListAsync();
                data = Table("Enrollments", ("StudentNumber", typeof(string)), ("StudentName", typeof(string)), ("ClassName", typeof(string)), ("Status", typeof(string)), ("EnrollmentDate", typeof(string)));
                foreach (var e in enrollments) data.Rows.Add(e.StudentNumber, e.StudentName, e.ClassName, e.Status, e.EnrollmentDate.ToString("yyyy-MM-dd"));
                columns = [("Student No.", "StudentNumber", 1.6), ("Student", "StudentName", 2.4), ("Class", "ClassName", 2.2), ("Status", "Status", 1.5), ("Date", "EnrollmentDate", 1.7)];
                break;
        }

        StiReport report;
        try { report = factory.Create(title, data, columns); }
        catch (Exception) { return Problem("The report could not be generated. Check the Stimulsoft runtime and template configuration."); }
        return StiReactViewer.GetReportResult(this, report);
    }

    [HttpPost]
    public IActionResult ViewerEvent()
    {
        if (!TrySetSessionPrincipal()) return Unauthorized();
        return StiReactViewer.ViewerEventResult(this);
    }

    private bool TrySetSessionPrincipal()
    {
        if (!sessions.TryGet(Request.Query["session"].FirstOrDefault(), out var principal)) return false;
        HttpContext.User = principal;
        return true;
    }

    private async Task<List<DaneshSchool.Domain.Entities.Student>> ScopedStudents(int userId, string role)
    {
        var query = db.Students.AsNoTracking().Where(x => x.IsActive);
        if (role is "Admin" or "Staff") return await query.OrderBy(x => x.LastName).ToListAsync();
        if (role == "Student") return await query.Where(x => x.UserId == userId).ToListAsync();
        if (role == "Parent") return await query.Where(x => x.Guardians.Any(g => g.UserId == userId)).OrderBy(x => x.LastName).ToListAsync();
        if (role == "Teacher") return await query.Where(x => x.Enrollments.Any(e => e.Class!.Teacher!.UserId == userId)).OrderBy(x => x.LastName).ToListAsync();
        return [];
    }

    private static DataTable Table(string name, params (string Name, Type Type)[] columns)
    {
        var table = new DataTable(name);
        foreach (var column in columns) table.Columns.Add(column.Name, column.Type);
        return table;
    }
}
