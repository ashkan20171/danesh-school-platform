using DaneshSchool.API.Security;
using System.Security.Claims;
using DaneshSchool.Domain.Entities;
using DaneshSchool.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DaneshSchool.API.Controllers;

[ApiController, Route("api/hr"), Authorize]
public sealed class HrController(SchoolDbContext db) : ControllerBase
{
    private int UserId => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;
    private string Role => User.FindFirstValue(ClaimTypes.Role) ?? "";
    private bool CanManage => Role is "Admin" or "Staff";

    public sealed record EmployeeRequest(int UserId, string EmployeeNumber, string Department, string Position,
        DateOnly HireDate, string ContractType, decimal MonthlyBaseSalary, string Currency = "EUR");
    public sealed record AttendanceRequest(int EmployeeId, DateOnly AttendanceDate, DateTime? CheckInUtc,
        DateTime? CheckOutUtc, string Status, string? Notes);
    public sealed record LeaveRequest(string LeaveType, DateOnly StartsOn, DateOnly EndsOn, decimal RequestedDays, string Reason);
    public sealed record LeaveDecision(string Status, string? ReviewNote);
    public sealed record PayrollGenerateRequest(int Year, int Month, decimal DefaultAllowance = 0, decimal DefaultDeduction = 0);
    public sealed record PayrollPayRequest(string? PaymentReference);

    [HttpGet("employees"), Authorize(Roles = "Admin,Staff")]
    [PermissionAuthorize("hr.view")]
    public async Task<IActionResult> Employees(CancellationToken ct) => Ok(await db.EmployeeProfiles.AsNoTracking()
        .Include(x => x.User).Where(x => x.IsActive).OrderBy(x => x.EmployeeNumber)
        .Select(x => new { x.Id, x.UserId, x.User!.FullName, x.User.Email, x.EmployeeNumber, x.Department, x.Position,
            x.HireDate, x.ContractType, x.MonthlyBaseSalary, x.Currency, x.IsActive }).ToListAsync(ct));

    [HttpGet("available-users"), Authorize(Roles = "Admin,Staff")]
    [PermissionAuthorize("hr.view")]
    public async Task<IActionResult> AvailableUsers(CancellationToken ct) => Ok(await db.Users.AsNoTracking()
        .Where(x => x.IsActive && (x.Role == "Staff" || x.Role == "Teacher") && !db.EmployeeProfiles.Any(e => e.UserId == x.Id))
        .OrderBy(x => x.FullName).Select(x => new { x.Id, x.FullName, x.Email, x.Role }).ToListAsync(ct));

    [HttpPost("employees"), Authorize(Roles = "Admin,Staff")]
    [PermissionAuthorize("hr.manage")]
    public async Task<IActionResult> CreateEmployee(EmployeeRequest r, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(r.EmployeeNumber) || string.IsNullOrWhiteSpace(r.Department) ||
            string.IsNullOrWhiteSpace(r.Position) || r.MonthlyBaseSalary < 0 || r.MonthlyBaseSalary > 9999999999999999m ||
            r.EmployeeNumber.Length > 40 || r.Department.Length > 100 || r.Position.Length > 120 ||
            string.IsNullOrWhiteSpace(r.Currency) || r.Currency.Length != 3 || !r.Currency.All(char.IsLetter) ||
            !new[] { "Permanent", "FixedTerm", "PartTime", "Hourly" }.Contains(r.ContractType))
            return BadRequest(new { message = "Employee details are invalid." });
        var user = await db.Users.SingleOrDefaultAsync(x => x.Id == r.UserId && x.IsActive && (x.Role == "Staff" || x.Role == "Teacher"), ct);
        if (user is null) return BadRequest(new { message = "Select an active Staff or Teacher account." });
        if (await db.EmployeeProfiles.AnyAsync(x => x.UserId == r.UserId || x.EmployeeNumber == r.EmployeeNumber.Trim(), ct))
            return Conflict(new { message = "This account or employee number is already assigned." });
        var employee = new EmployeeProfile { UserId = r.UserId, EmployeeNumber = r.EmployeeNumber.Trim(), Department = r.Department.Trim(),
            Position = r.Position.Trim(), HireDate = r.HireDate, ContractType = r.ContractType, MonthlyBaseSalary = r.MonthlyBaseSalary,
            Currency = r.Currency.ToUpperInvariant() };
        db.EmployeeProfiles.Add(employee);
        await db.SaveChangesAsync(ct);
        return Created($"/api/hr/employees/{employee.Id}", new { employee.Id });
    }

    [HttpGet("me")]
    public async Task<IActionResult> Me(CancellationToken ct)
    {
        var item = await db.EmployeeProfiles.AsNoTracking().Where(x => x.UserId == UserId && x.IsActive)
            .Select(x => new { x.Id, x.EmployeeNumber, x.Department, x.Position, x.HireDate, x.ContractType, x.MonthlyBaseSalary, x.Currency }).SingleOrDefaultAsync(ct);
        return item is null ? NotFound(new { message = "No employee profile is linked to this account." }) : Ok(item);
    }

    [HttpGet("employees/{employeeId:int}/contracts"), Authorize(Roles = "Admin,Staff")]
    [PermissionAuthorize("hr.view")]
    public async Task<IActionResult> Contracts(int employeeId, CancellationToken ct)
    {
        if (!await db.EmployeeProfiles.AnyAsync(x => x.Id == employeeId, ct)) return NotFound();
        return Ok(await db.EmploymentContracts.AsNoTracking().Where(x => x.EmployeeId == employeeId)
            .OrderByDescending(x => x.StartsOn).Select(x => new { x.Id, x.ContractNumber, x.ContractType, x.StartsOn, x.EndsOn, x.MonthlySalary, x.Currency, x.Status }).ToListAsync(ct));
    }

    [HttpPost("employees/{employeeId:int}/contracts"), Authorize(Roles = "Admin,Staff")]
    [PermissionAuthorize("hr.manage")]
    public async Task<IActionResult> AddContract(int employeeId, [FromBody] ContractRequest r, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(r.ContractNumber) || r.ContractNumber.Length > 50 || r.MonthlySalary < 0 || r.MonthlySalary > 9999999999999999m ||
            !new[] { "Permanent", "FixedTerm", "PartTime", "Hourly" }.Contains(r.ContractType) ||
            (r.EndsOn.HasValue && r.EndsOn.Value < r.StartsOn) || string.IsNullOrWhiteSpace(r.Currency) || r.Currency.Length != 3 || !r.Currency.All(char.IsLetter))
            return BadRequest(new { message = "Contract details are invalid." });
        if (!await db.EmployeeProfiles.AnyAsync(x => x.Id == employeeId, ct)) return NotFound();
        if (await db.EmploymentContracts.AnyAsync(x => x.ContractNumber == r.ContractNumber.Trim(), ct)) return Conflict(new { message = "Contract number already exists." });
        var item = new EmploymentContract { EmployeeId = employeeId, ContractNumber = r.ContractNumber.Trim(), ContractType = r.ContractType,
            StartsOn = r.StartsOn, EndsOn = r.EndsOn, MonthlySalary = r.MonthlySalary, Currency = r.Currency.ToUpperInvariant(), Status = "Active" };
        db.EmploymentContracts.Add(item); await db.SaveChangesAsync(ct); return Created($"/api/hr/employees/{employeeId}/contracts/{item.Id}", new { item.Id });
    }

    public sealed record ContractRequest(string ContractNumber, string ContractType, DateOnly StartsOn, DateOnly? EndsOn, decimal MonthlySalary, string Currency = "EUR");

    [HttpGet("my-payslips")]
    public async Task<IActionResult> MyPayslips(CancellationToken ct)
    {
        return Ok(await db.PayrollSlips.AsNoTracking().Where(x => x.Employee!.UserId == UserId && x.Period!.Status != "Draft")
            .OrderByDescending(x => x.Period!.Year).ThenByDescending(x => x.Period!.Month)
            .Select(x => new { x.Id, x.Period!.Year, x.Period.Month, x.BaseSalary, x.Allowances, x.Deductions, x.GrossPay, x.NetPay, x.Currency, x.PaidAtUtc, x.PaymentReference, PayrollStatus = x.Period.Status }).Take(36).ToListAsync(ct));
    }

    [HttpGet("attendance")]
    public async Task<IActionResult> Attendance([FromQuery] int? employeeId, [FromQuery] DateOnly? from, [FromQuery] DateOnly? to, CancellationToken ct)
    {
        var query = db.StaffAttendances.AsNoTracking().Include(x => x.Employee).ThenInclude(x => x!.User).AsQueryable();
        if (!CanManage) query = query.Where(x => x.Employee!.UserId == UserId);
        else if (employeeId.HasValue) query = query.Where(x => x.EmployeeId == employeeId.Value);
        if (from.HasValue) query = query.Where(x => x.AttendanceDate >= from.Value);
        if (to.HasValue) query = query.Where(x => x.AttendanceDate <= to.Value);
        return Ok(await query.OrderByDescending(x => x.AttendanceDate).Take(500)
            .Select(x => new { x.Id, x.EmployeeId, x.Employee!.EmployeeNumber, EmployeeName = x.Employee.User!.FullName,
                x.AttendanceDate, x.CheckInUtc, x.CheckOutUtc, x.Status, x.Notes }).ToListAsync(ct));
    }

    [HttpPost("attendance"), Authorize(Roles = "Admin,Staff")]
    [PermissionAuthorize("hr.manage")]
    public async Task<IActionResult> RecordAttendance(AttendanceRequest r, CancellationToken ct)
    {
        var validStatuses = new[] { "Present", "Absent", "Late", "Leave", "Remote" };
        if (!validStatuses.Contains(r.Status) || (r.CheckInUtc.HasValue && r.CheckOutUtc.HasValue && r.CheckOutUtc <= r.CheckInUtc) || (r.Notes?.Length ?? 0) > 500)
            return BadRequest(new { message = "Attendance details are invalid." });
        if (!await db.EmployeeProfiles.AnyAsync(x => x.Id == r.EmployeeId && x.IsActive, ct)) return NotFound();
        var item = await db.StaffAttendances.SingleOrDefaultAsync(x => x.EmployeeId == r.EmployeeId && x.AttendanceDate == r.AttendanceDate, ct);
        if (item is null) { item = new StaffAttendance { EmployeeId = r.EmployeeId, AttendanceDate = r.AttendanceDate }; db.StaffAttendances.Add(item); }
        item.CheckInUtc = r.CheckInUtc; item.CheckOutUtc = r.CheckOutUtc; item.Status = r.Status; item.Notes = r.Notes?.Trim(); item.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct); return Ok(new { item.Id });
    }

    [HttpGet("leave")]
    public async Task<IActionResult> LeaveRequests(CancellationToken ct)
    {
        var query = db.EmployeeLeaveRequests.AsNoTracking().Include(x => x.Employee).ThenInclude(x => x!.User).AsQueryable();
        if (!CanManage) query = query.Where(x => x.Employee!.UserId == UserId);
        return Ok(await query.OrderByDescending(x => x.CreatedAtUtc).Take(500).Select(x => new { x.Id, x.EmployeeId,
            x.Employee!.EmployeeNumber, EmployeeName = x.Employee.User!.FullName, x.LeaveType, x.StartsOn, x.EndsOn,
            x.RequestedDays, x.Reason, x.Status, x.ReviewNote, x.ReviewedAtUtc }).ToListAsync(ct));
    }

    [HttpPost("leave")]
    public async Task<IActionResult> RequestLeave(LeaveRequest r, CancellationToken ct)
    {
        var employee = await db.EmployeeProfiles.SingleOrDefaultAsync(x => x.UserId == UserId && x.IsActive, ct);
        if (employee is null) return NotFound(new { message = "Employee profile not found." });
        if (r.EndsOn < r.StartsOn || r.RequestedDays <= 0 || r.RequestedDays > (r.EndsOn.DayNumber - r.StartsOn.DayNumber + 1) || string.IsNullOrWhiteSpace(r.Reason) || r.Reason.Length > 1000 ||
            !new[] { "Annual", "Sick", "Unpaid", "Personal", "Other" }.Contains(r.LeaveType)) return BadRequest(new { message = "Leave request is invalid." });
        var overlap = await db.EmployeeLeaveRequests.AnyAsync(x => x.EmployeeId == employee.Id && x.Status != "Rejected" && x.StartsOn <= r.EndsOn && x.EndsOn >= r.StartsOn, ct);
        if (overlap) return Conflict(new { message = "An overlapping leave request already exists." });
        var item = new EmployeeLeaveRequest { EmployeeId = employee.Id, LeaveType = r.LeaveType, StartsOn = r.StartsOn,
            EndsOn = r.EndsOn, RequestedDays = r.RequestedDays, Reason = r.Reason.Trim() };
        db.EmployeeLeaveRequests.Add(item); await db.SaveChangesAsync(ct); return Created($"/api/hr/leave/{item.Id}", new { item.Id });
    }

    [HttpPatch("leave/{id:int}/decision"), Authorize(Roles = "Admin,Staff")]
    [PermissionAuthorize("hr.manage")]
    public async Task<IActionResult> DecideLeave(int id, LeaveDecision r, CancellationToken ct)
    {
        if (r.Status is not ("Approved" or "Rejected") || (r.ReviewNote?.Length ?? 0) > 1000) return BadRequest(new { message = "Decision must be Approved or Rejected and note must be under 1000 characters." });
        var item = await db.EmployeeLeaveRequests.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (item is null) return NotFound();
        if (item.Status != "Pending") return Conflict(new { message = "Only pending requests can be reviewed." });
        item.Status = r.Status; item.ReviewedByUserId = UserId; item.ReviewedAtUtc = DateTime.UtcNow; item.ReviewNote = r.ReviewNote?.Trim();
        await db.SaveChangesAsync(ct); return NoContent();
    }

    [HttpGet("payroll/periods"), Authorize(Roles = "Admin,Staff")]
    [PermissionAuthorize("hr.view")]
    public async Task<IActionResult> PayrollPeriods(CancellationToken ct) => Ok(await db.PayrollPeriods.AsNoTracking()
        .OrderByDescending(x => x.Year).ThenByDescending(x => x.Month)
        .Select(x => new { x.Id, x.Year, x.Month, x.Status, Employees = x.Slips.Count,
            PaidEmployees = x.Slips.Count(s => s.PaidAtUtc != null) }).ToListAsync(ct));

    [HttpPost("payroll/generate"), Authorize(Roles = "Admin")]
    [PermissionAuthorize("hr.manage")]
    public async Task<IActionResult> GeneratePayroll(PayrollGenerateRequest r, CancellationToken ct)
    {
        if (r.Year < 2000 || r.Year > 2200 || r.Month is < 1 or > 12 || r.DefaultAllowance < 0 || r.DefaultDeduction < 0 ||
            r.DefaultAllowance > 9999999999999999m || r.DefaultDeduction > 9999999999999999m)
            return BadRequest(new { message = "Payroll period or amounts are invalid." });
        if (await db.PayrollPeriods.AnyAsync(x => x.Year == r.Year && x.Month == r.Month, ct))
            return Conflict(new { message = "Payroll already exists for this period." });
        var employees = await db.EmployeeProfiles.Where(x => x.IsActive).OrderBy(x => x.Id).ToListAsync(ct);
        if (employees.Count == 0) return BadRequest(new { message = "No active employee profiles exist." });
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var period = new PayrollPeriod { Year = r.Year, Month = r.Month, CreatedByUserId = UserId, Status = "Draft" };
        db.PayrollPeriods.Add(period);
        foreach (var e in employees)
        {
            var gross = e.MonthlyBaseSalary + r.DefaultAllowance;
            var net = gross - r.DefaultDeduction;
            if (net < 0) return BadRequest(new { message = $"Deductions exceed gross pay for employee {e.EmployeeNumber}." });
            db.PayrollSlips.Add(new PayrollSlip { Period = period, EmployeeId = e.Id, BaseSalary = e.MonthlyBaseSalary,
                Allowances = r.DefaultAllowance, Deductions = r.DefaultDeduction, GrossPay = gross, NetPay = net, Currency = e.Currency });
        }
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
        return Created($"/api/hr/payroll/periods/{period.Id}", new { period.Id, period.Year, period.Month, Employees = employees.Count });
    }

    [HttpGet("payroll/periods/{id:int}/slips"), Authorize(Roles = "Admin,Staff")]
    [PermissionAuthorize("hr.view")]
    public async Task<IActionResult> PayrollSlips(int id, CancellationToken ct)
    {
        if (!await db.PayrollPeriods.AnyAsync(x => x.Id == id, ct)) return NotFound();
        return Ok(await db.PayrollSlips.AsNoTracking().Where(x => x.PeriodId == id).Include(x => x.Employee).ThenInclude(x => x!.User)
            .OrderBy(x => x.Employee!.EmployeeNumber).Select(x => new { x.Id, x.EmployeeId, x.Employee!.EmployeeNumber,
                EmployeeName = x.Employee.User!.FullName, x.BaseSalary, x.Allowances, x.Deductions, x.GrossPay, x.NetPay,
                x.Currency, x.PaidAtUtc, x.PaymentReference }).ToListAsync(ct));
    }

    [HttpPost("payroll/periods/{id:int}/approve"), Authorize(Roles = "Admin")]
    [PermissionAuthorize("hr.manage")]
    public async Task<IActionResult> ApprovePayroll(int id, CancellationToken ct)
    {
        var period = await db.PayrollPeriods.Include(x => x.Slips).SingleOrDefaultAsync(x => x.Id == id, ct);
        if (period is null) return NotFound();
        if (period.Status != "Draft" || period.Slips.Count == 0) return Conflict(new { message = "Only a non-empty draft payroll can be approved." });
        period.Status = "Approved"; period.UpdatedAtUtc = DateTime.UtcNow; await db.SaveChangesAsync(ct); return NoContent();
    }

    [HttpPost("payroll/slips/{id:int}/pay"), Authorize(Roles = "Admin")]
    [PermissionAuthorize("hr.manage")]
    public async Task<IActionResult> MarkPaid(int id, PayrollPayRequest r, CancellationToken ct)
    {
        var slip = await db.PayrollSlips.Include(x => x.Period).SingleOrDefaultAsync(x => x.Id == id, ct);
        if (slip is null) return NotFound();
        if (slip.Period!.Status != "Approved") return Conflict(new { message = "Payroll period must be approved before payment." });
        if (slip.PaidAtUtc.HasValue) return Conflict(new { message = "This payslip is already marked as paid." });
        if ((r.PaymentReference?.Length ?? 0) > 100) return BadRequest(new { message = "Payment reference is too long." });
        slip.PaidAtUtc = DateTime.UtcNow; slip.PaymentReference = r.PaymentReference?.Trim();
        if (await db.PayrollSlips.Where(x => x.PeriodId == slip.PeriodId && x.Id != slip.Id).AllAsync(x => x.PaidAtUtc != null, ct))
            slip.Period.Status = "Paid";
        await db.SaveChangesAsync(ct); return NoContent();
    }
}
