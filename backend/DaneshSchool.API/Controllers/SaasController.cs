using DaneshSchool.Domain.Entities;
using DaneshSchool.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Text.Json;
using System.Data;

namespace DaneshSchool.API.Controllers;

[ApiController]
[Route("api/saas")]
[Authorize]
public sealed class SaasController(SchoolDbContext db, ITenantContext tenantContext, DaneshSchool.API.Services.StripeCheckoutService stripeCheckout) : ControllerBase
{
    [HttpGet("plans")]
    public async Task<IActionResult> Plans() => Ok(await db.SubscriptionPlans.AsNoTracking()
        .Where(x => x.IsActive).OrderBy(x => x.SortOrder)
        .Select(x => new { x.Id, x.Code, x.NameFa, x.NameEn, x.MonthlyPrice, x.AnnualPrice, x.Currency,
            x.MaxStudents, x.MaxUsers, x.MaxBranches, features = x.FeaturesJson })
        .ToListAsync());

    [HttpPost("platform/plans")]
    [Authorize(Roles = "PlatformAdmin")]
    public async Task<IActionResult> CreatePlan(SubscriptionPlanRequest request)
    {
        if (!IsValidPlan(request)) return BadRequest(new { message = "Plan code, names, prices, limits and ISO currency must be valid." });
        var code = request.Code.Trim().ToLowerInvariant();
        if (await db.SubscriptionPlans.AnyAsync(x => x.Code == code)) return Conflict(new { message = "Plan code already exists." });
        var plan = new SubscriptionPlan {
            Code = code, NameFa = request.NameFa.Trim(), NameEn = request.NameEn.Trim(),
            MonthlyPrice = request.MonthlyPrice, AnnualPrice = request.AnnualPrice,
            Currency = request.Currency.Trim().ToUpperInvariant(), MaxStudents = request.MaxStudents,
            MaxUsers = request.MaxUsers, MaxBranches = request.MaxBranches,
            FeaturesJson = JsonSerializer.Serialize(request.Features ?? []), IsActive = request.IsActive,
            SortOrder = request.SortOrder
        };
        db.SubscriptionPlans.Add(plan);
        await db.SaveChangesAsync();
        return Created($"/api/saas/plans/{plan.Id}", new { plan.Id, plan.Code });
    }

    [HttpPut("platform/plans/{id:int}")]
    [Authorize(Roles = "PlatformAdmin")]
    public async Task<IActionResult> UpdatePlan(int id, SubscriptionPlanRequest request)
    {
        if (!IsValidPlan(request)) return BadRequest(new { message = "Plan code, names, prices, limits and ISO currency must be valid." });
        var plan = await db.SubscriptionPlans.SingleOrDefaultAsync(x => x.Id == id);
        if (plan is null) return NotFound();
        var code = request.Code.Trim().ToLowerInvariant();
        if (await db.SubscriptionPlans.AnyAsync(x => x.Id != id && x.Code == code)) return Conflict(new { message = "Plan code already exists." });
        plan.Code = code; plan.NameFa = request.NameFa.Trim(); plan.NameEn = request.NameEn.Trim();
        plan.MonthlyPrice = request.MonthlyPrice; plan.AnnualPrice = request.AnnualPrice;
        plan.Currency = request.Currency.Trim().ToUpperInvariant(); plan.MaxStudents = request.MaxStudents;
        plan.MaxUsers = request.MaxUsers; plan.MaxBranches = request.MaxBranches;
        plan.FeaturesJson = JsonSerializer.Serialize(request.Features ?? []);
        plan.IsActive = request.IsActive; plan.SortOrder = request.SortOrder;
        await db.SaveChangesAsync();
        return Ok(new { plan.Id, plan.Code, plan.IsActive });
    }

    [HttpGet("subscription")]
    [Authorize(Roles = "Admin,Staff")]
    public async Task<IActionResult> CurrentSubscription()
    {
        var subscription = await db.TenantSubscriptions.AsNoTracking()
            .Include(x => x.Plan).Where(x => x.TenantId == tenantContext.TenantId)
            .OrderByDescending(x => x.CreatedAtUtc).FirstOrDefaultAsync();
        if (subscription is null) return Ok(new { status = "Unsubscribed", plan = (object?)null, invoices = Array.Empty<object>() });
        var invoices = await db.SubscriptionInvoices.AsNoTracking()
            .Where(x => x.SubscriptionId == subscription.Id)
            .OrderByDescending(x => x.IssuedAtUtc)
            .Select(x => new { x.Id, x.InvoiceNumber, x.Total, x.Currency, x.Status, x.IssuedAtUtc, x.DueAtUtc, x.PaidAtUtc })
            .ToListAsync();
        return Ok(new { subscription.Id, subscription.Status, subscription.BillingCycle, subscription.StartsAtUtc,
            subscription.CurrentPeriodStartsAtUtc, subscription.CurrentPeriodEndsAtUtc, subscription.TrialEndsAtUtc,
            subscription.CancelAtPeriodEnd, plan = subscription.Plan == null ? null : new {
                subscription.Plan.Code, subscription.Plan.NameFa, subscription.Plan.NameEn,
                subscription.Plan.MaxStudents, subscription.Plan.MaxUsers, subscription.Plan.MaxBranches,
                features = subscription.Plan.FeaturesJson }, invoices });
    }

    [HttpGet("usage")]
    [Authorize(Roles = "Admin,Staff")]
    public async Task<IActionResult> Usage()
    {
        var plan = await db.TenantSubscriptions.AsNoTracking().Where(x => x.TenantId == tenantContext.TenantId &&
                (x.Status == "Active" || x.Status == "Trial"))
            .OrderByDescending(x => x.CreatedAtUtc).Select(x => x.Plan).FirstOrDefaultAsync();
        var students = await db.Students.CountAsync();
        var users = await db.Users.CountAsync(x => x.Role != "PlatformAdmin");
        var branches = await db.Branches.CountAsync(x => x.IsActive);
        return Ok(new {
            students = new { used = students, limit = plan?.MaxStudents ?? 0, reached = plan is not null && students >= plan.MaxStudents },
            users = new { used = users, limit = plan?.MaxUsers ?? 0, reached = plan is not null && users >= plan.MaxUsers },
            branches = new { used = branches, limit = plan?.MaxBranches ?? 0, reached = plan is not null && branches >= plan.MaxBranches }
        });
    }

    [HttpPost("subscribe")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Subscribe(SubscribeRequest request)
    {
        if (request.BillingCycle is not ("Monthly" or "Annual")) return BadRequest(new { message = "BillingCycle must be Monthly or Annual." });
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var plan = await db.SubscriptionPlans.SingleOrDefaultAsync(x => x.Id == request.PlanId && x.IsActive);
        if (plan is null) return NotFound(new { message = "The selected plan is unavailable." });
        if (await db.TenantSubscriptions.AnyAsync(x => x.Status == "Pending"))
            return Conflict(new { message = "A subscription request is already awaiting payment confirmation." });
        var now = DateTime.UtcNow;
        var amount = request.BillingCycle == "Annual" ? plan.AnnualPrice : plan.MonthlyPrice;
        var periodEnd = request.BillingCycle == "Annual" ? now.AddYears(1) : now.AddMonths(1);
        if (amount == 0m)
        {
            var previousActive = await db.TenantSubscriptions.Where(x => x.TenantId == tenantContext.TenantId && x.Status == "Active").ToListAsync();
            foreach (var old in previousActive) old.Status = "Cancelled";
            var freeSubscription = new TenantSubscription { PlanId = plan.Id, Status = "Active", BillingCycle = request.BillingCycle, StartsAtUtc = now, CurrentPeriodStartsAtUtc = now, CurrentPeriodEndsAtUtc = periodEnd, TrialEndsAtUtc = null };
            db.TenantSubscriptions.Add(freeSubscription);
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
            return Created($"/api/saas/subscription", new { subscriptionId = freeSubscription.Id, id = (int?)null, isFree = true, status = freeSubscription.Status, currentPeriodEndsAtUtc = freeSubscription.CurrentPeriodEndsAtUtc });
        }
        var subscription = new TenantSubscription {
            PlanId = plan.Id, Status = "Pending", BillingCycle = request.BillingCycle,
            StartsAtUtc = now, CurrentPeriodStartsAtUtc = now,
            CurrentPeriodEndsAtUtc = periodEnd,
            TrialEndsAtUtc = null
        };
        db.TenantSubscriptions.Add(subscription);
        await db.SaveChangesAsync();
        var invoice = new SubscriptionInvoice {
            SubscriptionId = subscription.Id,
            InvoiceNumber = $"DS-{tenantContext.TenantId:D4}-{now:yyyyMMdd}-{Guid.NewGuid():N}"[..34].ToUpperInvariant(),
            Subtotal = amount, TaxAmount = 0m, Total = amount, Currency = plan.Currency,
            Status = "Pending", IssuedAtUtc = now, DueAtUtc = now.AddDays(7)
        };
        db.SubscriptionInvoices.Add(invoice);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return Created($"/api/saas/invoices/{invoice.Id}", new {
            subscriptionId = subscription.Id, invoice.Id, invoice.InvoiceNumber, invoice.Total, invoice.Currency,
            invoice.Status, checkoutEndpoint = $"/api/saas/invoices/{invoice.Id}/checkout"
        });
    }

    [HttpPost("invoices/{invoiceId:int}/checkout")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> CreateCheckout(int invoiceId, CancellationToken ct)
    {
        var invoice = await db.SubscriptionInvoices.Include(x => x.Subscription).SingleOrDefaultAsync(x => x.Id == invoiceId && x.TenantId == tenantContext.TenantId);
        if (invoice is null) return NotFound();
        if (invoice.Status == "Paid") return Conflict(new { message = "This invoice has already been paid." });
        if (invoice.Status != "Pending" || invoice.Subscription is null || invoice.Subscription.Status != "Pending")
            return Conflict(new { message = "Only a pending subscription invoice can be checked out." });
        var plan = await db.SubscriptionPlans.SingleOrDefaultAsync(x => x.Id == invoice.Subscription.PlanId);
        if (plan is null) return Conflict(new { message = "The subscription plan is no longer available." });
        if (!string.IsNullOrWhiteSpace(invoice.StripeCheckoutUrl) && invoice.StripeCheckoutExpiresAtUtc > DateTime.UtcNow.AddSeconds(30))
            return Ok(new { provider = "Stripe", checkoutUrl = invoice.StripeCheckoutUrl, invoiceId = invoice.Id, invoice.InvoiceNumber, expiresAtUtc = invoice.StripeCheckoutExpiresAtUtc });
        try
        {
            var session = await stripeCheckout.CreateSubscriptionCheckoutAsync(invoice.Subscription, invoice, plan, tenantContext.TenantId, ct);
            invoice.StripeCheckoutSessionId = session.SessionId;
            invoice.StripeCheckoutUrl = session.Url;
            invoice.StripeCheckoutExpiresAtUtc = session.ExpiresAtUtc;
            invoice.UpdatedAtUtc = DateTime.UtcNow;
            await db.SaveChangesAsync(ct);
            return Ok(new { provider = "Stripe", checkoutUrl = session.Url, invoiceId = invoice.Id, invoice.InvoiceNumber, expiresAtUtc = session.ExpiresAtUtc });
        }
        catch (InvalidOperationException ex)
        {
            return StatusCode(503, new { message = ex.Message });
        }
        catch (HttpRequestException)
        {
            return StatusCode(502, new { message = "Payment provider is temporarily unavailable. Please retry." });
        }
    }

    [HttpPost("subscription/cancel")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> CancelAtPeriodEnd()
    {
        var subscription = await db.TenantSubscriptions.Where(x => x.TenantId == tenantContext.TenantId && x.Status == "Active")
            .OrderByDescending(x => x.CreatedAtUtc).FirstOrDefaultAsync();
        if (subscription is null) return NotFound();
        if (!string.IsNullOrWhiteSpace(subscription.ProviderSubscriptionId))
        {
            try { await stripeCheckout.CancelAtPeriodEndAsync(subscription.ProviderSubscriptionId, HttpContext.RequestAborted); }
            catch (InvalidOperationException ex) { return StatusCode(503, new { message = ex.Message }); }
            catch (HttpRequestException) { return StatusCode(502, new { message = "Payment provider could not schedule cancellation. Please retry." }); }
        }
        subscription.CancelAtPeriodEnd = true;
        subscription.CancelledAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return Ok(new { subscription.Id, subscription.CancelAtPeriodEnd, subscription.CurrentPeriodEndsAtUtc });
    }

    [HttpGet("platform/overview")]
    [Authorize(Roles = "PlatformAdmin")]
    public async Task<IActionResult> PlatformOverview()
    {
        var subscriptions = db.TenantSubscriptions.IgnoreQueryFilters().AsNoTracking();
        var rows = await subscriptions.Include(x => x.Plan).Select(x => new {
            x.TenantId, x.Status, x.BillingCycle, x.CurrentPeriodEndsAtUtc,
            plan = x.Plan == null ? "Unknown" : x.Plan.Code
        }).ToListAsync();
        var tenants = await db.Tenants.IgnoreQueryFilters().AsNoTracking()
            .Select(x => new { x.Id, x.Name, x.Slug, x.Status, x.Currency }).ToListAsync();
        return Ok(new {
            tenantCount = tenants.Count,
            activeSubscriptions = rows.Count(x => x.Status == "Active"),
            trialSubscriptions = rows.Count(x => x.Status == "Trial"),
            pendingSubscriptions = rows.Count(x => x.Status == "Pending"),
            overdueSubscriptions = rows.Count(x => x.Status == "PastDue" || (x.Status == "Active" && x.CurrentPeriodEndsAtUtc < DateTime.UtcNow)),
            collectedRevenue = await db.SubscriptionInvoices.IgnoreQueryFilters().Where(x => x.Status == "Paid").GroupBy(x => x.Currency)
                .Select(g => new { currency = g.Key, total = g.Sum(x => x.Total) }).ToListAsync(),
            tenants, subscriptions = rows
        });
    }

    [HttpPost("platform/invoices/{invoiceId:int}/confirm-payment")]
    [Authorize(Roles = "PlatformAdmin")]
    public async Task<IActionResult> ConfirmPayment(int invoiceId, ConfirmSubscriptionPaymentRequest request)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var invoice = await db.SubscriptionInvoices.IgnoreQueryFilters()
            .Include(x => x.Subscription).SingleOrDefaultAsync(x => x.Id == invoiceId);
        if (invoice is null) return NotFound();
        if (invoice.Status == "Paid") return Conflict(new { message = "Invoice has already been paid." });
        if (request.Amount != invoice.Total || !string.Equals(request.Currency, invoice.Currency, StringComparison.OrdinalIgnoreCase) ||
            (request.Reference?.Length ?? 0) > 160)
            return BadRequest(new { message = "Payment amount and currency must exactly match the invoice; reference must be 160 characters or fewer." });
        var now = DateTime.UtcNow;
        tenantContext.SetTenantId(invoice.TenantId);
        db.SubscriptionPayments.Add(new SubscriptionPayment {
            TenantId = invoice.TenantId, InvoiceId = invoice.Id, Amount = request.Amount,
            Currency = invoice.Currency, Provider = "Manual", Status = "Confirmed",
            ProviderReference = string.IsNullOrWhiteSpace(request.Reference) ? null : request.Reference.Trim(),
            Notes = "Manually reconciled by platform administrator.", CreatedAtUtc = now, ConfirmedAtUtc = now
        });
        invoice.Status = "Paid";
        invoice.PaidAtUtc = now;
        if (invoice.Subscription is not null)
        {
            var previous = await db.TenantSubscriptions.IgnoreQueryFilters()
                .Where(x => x.TenantId == invoice.TenantId && x.Id != invoice.SubscriptionId && x.Status == "Active")
                .ToListAsync();
            foreach (var old in previous) old.Status = "Cancelled";
            invoice.Subscription.Status = "Active";
            invoice.Subscription.StartsAtUtc = now;
            invoice.Subscription.CurrentPeriodStartsAtUtc = now;
            invoice.Subscription.CurrentPeriodEndsAtUtc = invoice.Subscription.BillingCycle == "Annual" ? now.AddYears(1) : now.AddMonths(1);
            invoice.Subscription.TrialEndsAtUtc = null;
            invoice.Subscription.GracePeriodEndsAtUtc = null;
        }
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return Ok(new { invoice.Id, invoice.Status, invoice.PaidAtUtc, subscriptionStatus = invoice.Subscription?.Status });
    }

    [HttpGet("platform/invoices")]
    [Authorize(Roles = "PlatformAdmin")]
    public async Task<IActionResult> PlatformInvoices([FromQuery] string? status)
    {
        var query = db.SubscriptionInvoices.IgnoreQueryFilters().AsNoTracking().Include(x => x.Subscription).AsQueryable();
        if (!string.IsNullOrWhiteSpace(status)) query = query.Where(x => x.Status == status);
        return Ok(await query.OrderByDescending(x => x.IssuedAtUtc).Select(x => new {
            x.Id, x.TenantId, x.InvoiceNumber, x.Total, x.Currency, x.Status, x.IssuedAtUtc, x.DueAtUtc,
            subscriptionId = x.SubscriptionId
        }).ToListAsync());
    }

    private static bool IsValidPlan(SubscriptionPlanRequest request) =>
        !string.IsNullOrWhiteSpace(request.Code) && request.Code.Trim().Length <= 40 &&
        request.Code.Trim().All(c => char.IsAsciiLetterOrDigit(c) || c == '-') &&
        !string.IsNullOrWhiteSpace(request.NameFa) && request.NameFa.Trim().Length <= 120 &&
        !string.IsNullOrWhiteSpace(request.NameEn) && request.NameEn.Trim().Length <= 120 &&
        request.MonthlyPrice >= 0 && request.AnnualPrice >= 0 &&
        request.MaxStudents > 0 && request.MaxUsers > 0 && request.MaxBranches > 0 &&
        request.Currency?.Trim().Length == 3 && request.Currency.Trim().All(char.IsAsciiLetter) &&
        (request.Features?.Length ?? 0) <= 100 && (request.Features?.All(x => !string.IsNullOrWhiteSpace(x) && x.Length <= 80) ?? true);
}

public sealed record SubscriptionPlanRequest(string Code, string NameFa, string NameEn, decimal MonthlyPrice, decimal AnnualPrice,
    string Currency, int MaxStudents, int MaxUsers, int MaxBranches, string[]? Features, bool IsActive = true, int SortOrder = 0);
public sealed record SubscribeRequest(int PlanId, string BillingCycle);
public sealed record ConfirmSubscriptionPaymentRequest(decimal Amount, string Currency, string? Reference);

