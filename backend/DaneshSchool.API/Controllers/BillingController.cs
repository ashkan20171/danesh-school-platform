using DaneshSchool.API.Security;
using System.Security.Claims;
using DaneshSchool.Application.Contracts;
using DaneshSchool.Domain.Entities;
using DaneshSchool.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DaneshSchool.API.Controllers;

[ApiController, Route("api/billing")]
public sealed class BillingController(SchoolDbContext db) : ControllerBase
{
    private int UserId => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

    [Authorize(Roles = "Admin,Staff")]
    [PermissionAuthorize("finance.view")]
    [HttpGet("summary")]
    public async Task<IActionResult> Summary()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var invoices = db.FeeInvoices.AsNoTracking().Where(x => x.Status != "Cancelled");
        var rows = await invoices.Select(x => new { x.Id, x.DueDate, x.Currency, Total = x.Lines.Sum(l => (decimal?)l.Amount) ?? 0m, Paid = x.Payments.Where(p => p.Status == "Confirmed").Sum(p => (decimal?)p.Amount) ?? 0m }).ToListAsync();
        var byCurrency = rows.GroupBy(x => x.Currency).Select(g => new { currency = g.Key, invoiced = g.Sum(x => x.Total), collected = g.Sum(x => x.Paid), outstanding = g.Sum(x => Math.Max(0, x.Total - x.Paid)) }).ToList();
        return Ok(new { invoiceCount = rows.Count, overdue = rows.Count(x => x.DueDate < today && x.Paid < x.Total), byCurrency });
    }

    [Authorize(Roles = "Admin,Staff,Parent,Student")]
    [HttpGet("invoices")]
    public async Task<IActionResult> List([FromQuery] int? studentId, [FromQuery] string? status)
    {
        var query = db.FeeInvoices.AsNoTracking().Include(x => x.Student).Include(x => x.Lines).Include(x => x.Payments).AsQueryable();
        if (User.IsInRole("Student")) query = query.Where(x => x.Student!.UserId == UserId);
        else if (User.IsInRole("Parent")) query = query.Where(x => x.Student!.Guardians.Any(g => g.UserId == UserId));
        else if (studentId.HasValue) query = query.Where(x => x.StudentId == studentId.Value);
        if (!string.IsNullOrWhiteSpace(status)) query = query.Where(x => x.Status == status);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var data = await query.OrderByDescending(x => x.IssueDate).Take(500).Select(x => new {
            x.Id, x.InvoiceNumber, x.StudentId, studentName = x.Student!.FirstName + " " + x.Student.LastName,
            x.IssueDate, x.DueDate, x.Currency, x.Status, x.Notes,
            total = x.Lines.Sum(l => (decimal?)l.Amount) ?? 0m,
            paid = x.Payments.Where(p => p.Status == "Confirmed").Sum(p => (decimal?)p.Amount) ?? 0m,
            lines = x.Lines.Select(l => new { l.Id, l.Description, l.Quantity, l.UnitPrice, l.Amount }),
            payments = x.Payments.OrderByDescending(p => p.PaidAtUtc).Select(p => new { p.Id, p.Amount, p.PaidAtUtc, p.Method, p.Reference, p.Status, p.Notes })
        }).ToListAsync();
        return Ok(data.Select(x => new { x.Id, x.InvoiceNumber, x.StudentId, x.studentName, x.IssueDate, x.DueDate, x.Currency, x.Notes, x.total, x.paid, balance = Math.Max(0, x.total - x.paid), status = x.Status == "Cancelled" ? "Cancelled" : x.paid >= x.total ? "Paid" : x.paid > 0 ? "PartiallyPaid" : x.DueDate < today ? "Overdue" : "Issued", x.lines, x.payments }));
    }

    [Authorize(Roles = "Admin,Staff")]
    [PermissionAuthorize("finance.manage")]
    [HttpPost("invoices")]
    public async Task<IActionResult> CreateInvoice(CreateInvoiceRequest dto)
    {
        if (dto.Lines is null || dto.Lines.Count is < 1 or > 50 || dto.Lines.Any(x => string.IsNullOrWhiteSpace(x.Description) || x.Description.Length > 250 || x.Quantity <= 0 || x.Quantity > 100000 || x.UnitPrice < 0 || x.UnitPrice > 1000000000m))
            return BadRequest(new { message = "اقلام فاکتور معتبر نیستند." });
        if (dto.DueDate < dto.IssueDate || !new[] { "EUR", "USD", "IRR" }.Contains(dto.Currency?.ToUpperInvariant()))
            return BadRequest(new { message = "تاریخ یا واحد پول معتبر نیست." });
        if (!await db.Students.AnyAsync(x => x.Id == dto.StudentId && x.IsActive)) return BadRequest(new { message = "دانش‌آموز فعال یافت نشد." });
        var lines = dto.Lines.Select(x => new FeeInvoiceLine { Description = x.Description.Trim(), Quantity = decimal.Round(x.Quantity, 2), UnitPrice = decimal.Round(x.UnitPrice, 2), Amount = decimal.Round(x.Quantity * x.UnitPrice, 2) }).ToList();
        if (lines.Sum(x => x.Amount) <= 0 || lines.Sum(x => x.Amount) > 100000000000m) return BadRequest(new { message = "مبلغ فاکتور خارج از محدوده مجاز است." });
        var invoice = new FeeInvoice {
            InvoiceNumber = $"DS-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid():N}"[..24].ToUpperInvariant(),
            StudentId = dto.StudentId, IssueDate = dto.IssueDate, DueDate = dto.DueDate,
            Currency = dto.Currency.ToUpperInvariant(), Notes = dto.Notes?.Trim(), CreatedByUserId = UserId, Lines = lines
        };
        db.FeeInvoices.Add(invoice);
        await db.SaveChangesAsync();
        return CreatedAtAction(nameof(List), new { studentId = invoice.StudentId }, new { invoice.Id, invoice.InvoiceNumber, total = lines.Sum(x => x.Amount), invoice.Currency, invoice.Status });
    }

    [Authorize(Roles = "Admin,Staff")]
    [PermissionAuthorize("finance.manage")]
    [HttpPost("invoices/{invoiceId:int}/payments")]
    public async Task<IActionResult> RecordPayment(int invoiceId, RecordPaymentRequest dto)
    {
        if (dto.Amount <= 0 || dto.Amount > 100000000000m || !new[] { "Cash", "BankTransfer", "Card", "Other" }.Contains(dto.Method) || string.IsNullOrWhiteSpace(dto.Reference) || dto.Reference.Length > 100)
            return BadRequest(new { message = "اطلاعات پرداخت معتبر نیست." });
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        var invoice = await db.FeeInvoices.Include(x => x.Lines).Include(x => x.Payments).SingleOrDefaultAsync(x => x.Id == invoiceId);
        if (invoice is null) return NotFound();
        if (invoice.Status == "Cancelled") return Conflict(new { message = "فاکتور لغو شده است." });
        var total = invoice.Lines.Sum(x => x.Amount);
        var paid = invoice.Payments.Where(x => x.Status == "Confirmed").Sum(x => x.Amount);
        if (dto.Amount > total - paid) return BadRequest(new { message = "مبلغ پرداخت از مانده فاکتور بیشتر است." });
        var reference = dto.Reference.Trim();
        if (await db.FeePayments.AnyAsync(x => x.InvoiceId == invoiceId && x.Reference == reference))
            return Conflict(new { message = "این شماره پیگیری قبلاً برای همین فاکتور ثبت شده است." });
        var payment = new FeePayment { InvoiceId = invoiceId, Amount = decimal.Round(dto.Amount, 2), Method = dto.Method, Reference = reference, Notes = dto.Notes?.Trim(), RecordedByUserId = UserId, PaidAtUtc = DateTime.UtcNow };
        db.FeePayments.Add(payment);
        if (paid + payment.Amount >= total) invoice.Status = "Paid";
        invoice.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return Ok(new { payment.Id, payment.Amount, payment.PaidAtUtc, invoice.Status, balance = total - paid - payment.Amount });
    }

    [Authorize(Roles = "Admin,Staff")]
    [PermissionAuthorize("finance.manage")]
    [HttpPatch("invoices/{invoiceId:int}/cancel")]
    public async Task<IActionResult> Cancel(int invoiceId)
    {
        var invoice = await db.FeeInvoices.Include(x => x.Payments).SingleOrDefaultAsync(x => x.Id == invoiceId);
        if (invoice is null) return NotFound();
        if (invoice.Payments.Any(x => x.Status == "Confirmed")) return Conflict(new { message = "فاکتور دارای پرداخت ثبت‌شده است و قابل لغو نیست." });
        invoice.Status = "Cancelled"; invoice.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return NoContent();
    }
}
