using DaneshSchool.Domain.Entities;
using DaneshSchool.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DaneshSchool.API.Controllers;

[ApiController]
[Route("api/saas/platform/finance")]
[Authorize(Roles = "PlatformAdmin")]
public sealed class SaasFinanceController(SchoolDbContext db) : ControllerBase
{
    [HttpGet("overview")]
    public async Task<IActionResult> Overview(CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var subscriptions = await db.TenantSubscriptions.IgnoreQueryFilters().AsNoTracking()
            .Include(x => x.Plan).ToListAsync(ct);
        var active = subscriptions.Where(x => x.Status == "Active" && x.CurrentPeriodEndsAtUtc > now).ToList();
        var paidInvoices = await db.SubscriptionInvoices.IgnoreQueryFilters().AsNoTracking()
            .Where(x => x.Status == "Paid").ToListAsync(ct);
        var refunds = await db.SubscriptionRefundRequests.IgnoreQueryFilters().AsNoTracking()
            .Where(x => x.Status == "Completed").ToListAsync(ct);
        var churned = subscriptions.Count(x => x.Status == "Cancelled" && x.UpdatedAtUtc >= now.AddDays(-30));
        var opening = subscriptions.Count(x => x.Status == "Active" || (x.Status == "Cancelled" && x.UpdatedAtUtc >= now.AddDays(-30)));
        var disputes = await db.SubscriptionDisputes.IgnoreQueryFilters().AsNoTracking()
            .CountAsync(x => x.Status == "NeedsResponse" || x.Status == "UnderReview", ct);
        var pendingRefunds = await db.SubscriptionRefundRequests.IgnoreQueryFilters().AsNoTracking()
            .CountAsync(x => x.Status == "Requested" || x.Status == "Approved", ct);
        return Ok(new {
            currencyNote = "MRR/ARR are normalized per subscription currency; do not sum across currencies.",
            activeSubscriptions = active.Count, mrrByCurrency = active.GroupBy(x => x.Plan!.Currency)
                .Select(g => new { currency = g.Key, mrr = decimal.Round(g.Sum(x => x.BillingCycle == "Annual" ? x.Plan!.AnnualPrice / 12m : x.Plan!.MonthlyPrice), 2), arr = decimal.Round(g.Sum(x => x.BillingCycle == "Annual" ? x.Plan!.AnnualPrice : x.Plan!.MonthlyPrice * 12m), 2) }),
            paidInvoiceGrossLast30Days = paidInvoices.Where(x => x.PaidAtUtc >= now.AddDays(-30)).GroupBy(x => x.Currency).Select(g => new { currency = g.Key, amount = g.Sum(x => x.Total) }),
            refundsCompletedLast30Days = refunds.Where(x => x.ResolvedAtUtc >= now.AddDays(-30)).GroupBy(x => x.Currency).Select(g => new { currency = g.Key, amount = g.Sum(x => x.Amount) }),
            netCashCollectedByCurrencyLast30Days = paidInvoices.Where(x => x.PaidAtUtc >= now.AddDays(-30)).Select(x => x.Currency).Union(refunds.Where(x => x.ResolvedAtUtc >= now.AddDays(-30)).Select(x => x.Currency)).Distinct().Select(currency => new { currency, amount = paidInvoices.Where(x => x.Currency == currency && x.PaidAtUtc >= now.AddDays(-30)).Sum(x => x.Total) - refunds.Where(x => x.Currency == currency && x.ResolvedAtUtc >= now.AddDays(-30)).Sum(x => x.Amount) }),
            churnedSubscriptionsLast30Days = churned,
            churnRateLast30DaysPercent = opening == 0 ? 0 : decimal.Round((decimal)churned / opening * 100m, 2),
            pendingRefunds, openDisputes = disputes
        });
    }

    [HttpGet("invoices")]
    public async Task<IActionResult> Invoices([FromQuery] int take = 100, CancellationToken ct = default)
    {
        take = Math.Clamp(take, 1, 500);
        var rows = await db.SubscriptionInvoices.IgnoreQueryFilters().AsNoTracking()
            .OrderByDescending(x => x.IssuedAtUtc).Take(take)
            .Select(x => new { x.Id, x.TenantId, x.InvoiceNumber, x.Subtotal, x.TaxAmount, x.Total, x.Currency, x.Status, x.IssuedAtUtc, x.DueAtUtc, x.PaidAtUtc })
            .ToListAsync(ct);
        return Ok(rows);
    }

    [HttpGet("refunds")]
    public async Task<IActionResult> Refunds(CancellationToken ct) => Ok(await db.SubscriptionRefundRequests.IgnoreQueryFilters()
        .AsNoTracking().OrderByDescending(x => x.CreatedAtUtc)
        .Select(x => new { x.Id, x.TenantId, x.InvoiceId, x.Amount, x.Currency, x.Reason, x.Status, x.ProviderRefundId, x.ResolutionNote, x.CreatedAtUtc, x.ResolvedAtUtc }).ToListAsync(ct));

    [HttpPost("invoices/{invoiceId:int}/refund-requests")]
    public async Task<IActionResult> RequestRefund(int invoiceId, RefundRequestDto dto, CancellationToken ct)
    {
        if (dto.Amount <= 0 || string.IsNullOrWhiteSpace(dto.Reason) || dto.Reason.Trim().Length > 500)
            return BadRequest(new { message = "Refund amount and reason are required." });
        await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        var invoice = await db.SubscriptionInvoices.IgnoreQueryFilters().Include(x => x.Subscription)
            .SingleOrDefaultAsync(x => x.Id == invoiceId, ct);
        if (invoice is null) return NotFound();
        if (invoice.Status != "Paid") return Conflict(new { message = "Only paid invoices can be considered for refund." });
        var alreadyRequested = await db.SubscriptionRefundRequests.IgnoreQueryFilters()
            .Where(x => x.InvoiceId == invoiceId && x.Status != "Rejected")
            .SumAsync(x => (decimal?)x.Amount, ct) ?? 0m;
        if (dto.Amount > invoice.Total - alreadyRequested) return BadRequest(new { message = "Refund amount exceeds the refundable balance." });
        var row = new SubscriptionRefundRequest { TenantId = invoice.TenantId, InvoiceId = invoiceId,
            Amount = decimal.Round(dto.Amount, 2), Currency = invoice.Currency, Reason = dto.Reason.Trim() };
        db.SubscriptionRefundRequests.Add(row);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return Created($"/api/saas/platform/finance/refunds/{row.Id}", new { row.Id, row.Status, row.Amount, row.Currency });
    }

    [HttpPatch("refunds/{refundId:int}/resolve")]
    public async Task<IActionResult> ResolveRefund(int refundId, ResolveRefundDto dto, CancellationToken ct)
    {
        if (dto.Status is not ("Approved" or "Rejected" or "Completed") || (dto.ProviderRefundId?.Length ?? 0) > 160 || (dto.Note?.Length ?? 0) > 500)
            return BadRequest(new { message = "Invalid refund resolution." });
        var row = await db.SubscriptionRefundRequests.IgnoreQueryFilters().SingleOrDefaultAsync(x => x.Id == refundId, ct);
        if (row is null) return NotFound();
        if (row.Status is "Completed" or "Rejected") return Conflict(new { message = "Refund request is already closed." });
        if (dto.Status == "Completed" && string.IsNullOrWhiteSpace(dto.ProviderRefundId))
            return BadRequest(new { message = "A processor refund reference is required to mark a refund completed." });
        row.Status = dto.Status;
        row.ProviderRefundId = dto.ProviderRefundId?.Trim();
        row.ResolutionNote = dto.Note?.Trim();
        if (dto.Status is "Completed" or "Rejected") row.ResolvedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return Ok(new { row.Id, row.Status, row.ProviderRefundId, row.ResolvedAtUtc });
    }

    [HttpPost("disputes")]
    public async Task<IActionResult> RegisterDispute(RegisterDisputeDto dto, CancellationToken ct)
    {
        if (dto.InvoiceId <= 0 || string.IsNullOrWhiteSpace(dto.ProviderDisputeId) || dto.ProviderDisputeId.Length > 160 ||
            string.IsNullOrWhiteSpace(dto.Provider) || dto.Provider.Trim().Length > 30 || dto.Amount <= 0)
            return BadRequest(new { message = "Dispute details are invalid." });
        var invoice = await db.SubscriptionInvoices.IgnoreQueryFilters().SingleOrDefaultAsync(x => x.Id == dto.InvoiceId, ct);
        if (invoice is null) return NotFound();
        if (dto.Amount > invoice.Total) return BadRequest(new { message = "Dispute amount cannot exceed the invoice total." });
        if (await db.SubscriptionDisputes.IgnoreQueryFilters().AnyAsync(x => x.Provider == dto.Provider.Trim() && x.ProviderDisputeId == dto.ProviderDisputeId.Trim(), ct))
            return Conflict(new { message = "This provider dispute already exists." });
        var row = new SubscriptionDispute { TenantId = invoice.TenantId, InvoiceId = invoice.Id,
            Provider = string.IsNullOrWhiteSpace(dto.Provider) ? "Stripe" : dto.Provider.Trim(), ProviderDisputeId = dto.ProviderDisputeId.Trim(),
            Amount = dto.Amount, Currency = invoice.Currency, EvidenceDueAtUtc = dto.EvidenceDueAtUtc };
        db.SubscriptionDisputes.Add(row);
        await db.SaveChangesAsync(ct);
        return Created($"/api/saas/platform/finance/disputes/{row.Id}", new { row.Id, row.Status });
    }

    [HttpGet("disputes")]
    public async Task<IActionResult> Disputes(CancellationToken ct) => Ok(await db.SubscriptionDisputes.IgnoreQueryFilters()
        .AsNoTracking().OrderBy(x => x.EvidenceDueAtUtc)
        .Select(x => new { x.Id, x.TenantId, x.InvoiceId, x.Provider, x.ProviderDisputeId, x.Amount, x.Currency, x.Status, x.EvidenceDueAtUtc, x.ResolutionNote }).ToListAsync(ct));
}

public sealed record RefundRequestDto(decimal Amount, string Reason);
public sealed record ResolveRefundDto(string Status, string? ProviderRefundId, string? Note);
public sealed record RegisterDisputeDto(int InvoiceId, string Provider, string ProviderDisputeId, decimal Amount, DateTime? EvidenceDueAtUtc);
