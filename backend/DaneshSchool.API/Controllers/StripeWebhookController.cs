using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using DaneshSchool.Domain.Entities;
using DaneshSchool.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DaneshSchool.API.Controllers;

[ApiController]
[Route("api/webhooks/stripe")]
[AllowAnonymous]
public sealed class StripeWebhookController(SchoolDbContext db, IConfiguration configuration, ITenantContext tenantContext, ILogger<StripeWebhookController> logger) : ControllerBase
{
    [HttpPost]
    [RequestSizeLimit(1024 * 1024)]
    public async Task<IActionResult> Receive(CancellationToken ct)
    {
        var secret = configuration["Stripe:WebhookSecret"] ?? Environment.GetEnvironmentVariable("STRIPE_WEBHOOK_SECRET");
        if (string.IsNullOrWhiteSpace(secret)) return StatusCode(503, new { message = "Stripe webhook is not configured." });
        using var reader = new StreamReader(Request.Body, Encoding.UTF8);
        var payload = await reader.ReadToEndAsync(ct);
        if (!VerifySignature(payload, Request.Headers["Stripe-Signature"].ToString(), secret)) return Unauthorized();

        JsonDocument doc;
        try { doc = JsonDocument.Parse(payload); } catch (JsonException) { return BadRequest(); }
        using (doc)
        {
            var root = doc.RootElement;
            var eventId = root.TryGetProperty("id", out var idEl) ? idEl.GetString() : null;
            var eventType = root.TryGetProperty("type", out var typeEl) ? typeEl.GetString() : null;
            if (string.IsNullOrWhiteSpace(eventId) || string.IsNullOrWhiteSpace(eventType)) return BadRequest();

            await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
            if (await db.PaymentWebhookEvents.AnyAsync(x => x.Provider == "Stripe" && x.EventId == eventId, ct))
                return Ok(new { received = true, duplicate = true });
            var audit = new PaymentWebhookEvent { Provider = "Stripe", EventId = eventId, EventType = eventType, Status = "Received" };
            db.PaymentWebhookEvents.Add(audit);
            await db.SaveChangesAsync(ct);

            try
            {
                if (eventType is "checkout.session.completed" or "checkout.session.async_payment_succeeded")
                    await ProcessCheckoutCompleted(root.GetProperty("data").GetProperty("object"), ct);
                else if (eventType == "invoice.payment_succeeded")
                    await ProcessInvoicePaymentSucceeded(root.GetProperty("data").GetProperty("object"), ct);
                else if (eventType == "invoice.payment_failed")
                    await ProcessInvoicePaymentFailed(root.GetProperty("data").GetProperty("object"), ct);
                else if (eventType == "customer.subscription.deleted")
                    await ProcessSubscriptionDeleted(root.GetProperty("data").GetProperty("object"), ct);
                audit.Status = "Processed";
                audit.ProcessedAtUtc = DateTime.UtcNow;
                await db.SaveChangesAsync(ct);
                await tx.CommitAsync(ct);
                return Ok(new { received = true });
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Stripe webhook {EventId} processing failed", eventId);
                await tx.RollbackAsync(ct);
                return StatusCode(500, new { message = "Webhook processing failed; Stripe may retry this event." });
            }
        }
    }

    private async Task ProcessCheckoutCompleted(JsonElement session, CancellationToken ct)
    {
        if (session.TryGetProperty("payment_status", out var paymentStatus) && paymentStatus.GetString() != "paid") return;
        if (!TryMetadataInt(session, "invoiceId", out var invoiceId)) return;
        var invoice = await db.SubscriptionInvoices.IgnoreQueryFilters().Include(x => x.Subscription).SingleOrDefaultAsync(x => x.Id == invoiceId, ct);
        if (invoice is null || invoice.Status == "Paid") return;
        if (!TryMetadataInt(session, "tenantId", out var tenantId) || tenantId != invoice.TenantId) throw new InvalidOperationException("Stripe tenant metadata does not match the invoice.");
        tenantContext.SetTenantId(invoice.TenantId);
        var now = DateTime.UtcNow;
        var currencyFactor = CurrencyMinorUnitFactor(invoice.Currency);
        var amountTotal = session.TryGetProperty("amount_total", out var totalEl) && totalEl.TryGetInt64(out var cents) ? cents / currencyFactor : invoice.Total;
        var amountTax = session.TryGetProperty("total_details", out var details) && details.TryGetProperty("amount_tax", out var taxEl) && taxEl.TryGetInt64(out var taxCents) ? taxCents / currencyFactor : 0m;
        var currency = session.TryGetProperty("currency", out var currencyEl) ? currencyEl.GetString()?.ToUpperInvariant() : invoice.Currency;
        if (!string.Equals(currency, invoice.Currency, StringComparison.OrdinalIgnoreCase) || amountTotal < invoice.Subtotal || amountTax < 0m || Math.Abs((amountTotal - invoice.Subtotal) - amountTax) > 0.02m)
            throw new InvalidOperationException("Stripe amount, tax or currency does not match the invoice.");
        var receivedSessionId = session.TryGetProperty("id", out var sessionIdElement) ? sessionIdElement.GetString() : null;
        if (!string.IsNullOrWhiteSpace(invoice.StripeCheckoutSessionId) && !string.Equals(invoice.StripeCheckoutSessionId, receivedSessionId, StringComparison.Ordinal))
            throw new InvalidOperationException("Stripe Checkout Session does not match the invoice's latest checkout attempt.");
        invoice.TaxAmount = amountTax;
        invoice.Total = amountTotal;
        invoice.ProviderInvoiceId = session.TryGetProperty("invoice", out var checkoutInvoice) && checkoutInvoice.ValueKind == JsonValueKind.String ? checkoutInvoice.GetString() : invoice.ProviderInvoiceId;
        invoice.Status = "Paid";
        invoice.PaidAtUtc = now;
        var sub = invoice.Subscription ?? throw new InvalidOperationException("Subscription invoice has no subscription.");
        sub.Status = "Active";
        sub.StartsAtUtc = now;
        sub.CurrentPeriodStartsAtUtc = now;
        sub.CurrentPeriodEndsAtUtc = sub.BillingCycle == "Annual" ? now.AddYears(1) : now.AddMonths(1);
        sub.TrialEndsAtUtc = null;
        sub.GracePeriodEndsAtUtc = null;
        sub.ProviderCustomerId = session.TryGetProperty("customer", out var customer) ? customer.GetString() : null;
        sub.ProviderSubscriptionId = session.TryGetProperty("subscription", out var stripeSub) ? stripeSub.GetString() : null;
        var paymentReference = session.TryGetProperty("payment_intent", out var pi) ? pi.GetString() : session.GetProperty("id").GetString();
        if (!await db.SubscriptionPayments.IgnoreQueryFilters().AnyAsync(x => x.TenantId == invoice.TenantId && x.InvoiceId == invoice.Id && x.Provider == "Stripe" && x.ProviderReference == paymentReference, ct))
            db.SubscriptionPayments.Add(new SubscriptionPayment { TenantId = invoice.TenantId, InvoiceId = invoice.Id, Amount = amountTotal, Currency = invoice.Currency, Provider = "Stripe", Status = "Confirmed", ProviderReference = paymentReference, Notes = "Confirmed by verified Stripe webhook.", CreatedAtUtc = now, ConfirmedAtUtc = now });
        var previous = await db.TenantSubscriptions.IgnoreQueryFilters().Where(x => x.TenantId == invoice.TenantId && x.Id != sub.Id && x.Status == "Active").ToListAsync(ct);
        foreach (var old in previous) old.Status = "Cancelled";
    }

    private async Task ProcessInvoicePaymentSucceeded(JsonElement stripeInvoice, CancellationToken ct)
    {
        var stripeSubId = ReadStripeSubscriptionId(stripeInvoice);
        if (string.IsNullOrWhiteSpace(stripeSubId)) return;
        var sub = await db.TenantSubscriptions.IgnoreQueryFilters().SingleOrDefaultAsync(x => x.ProviderSubscriptionId == stripeSubId, ct);
        if (sub is null) return;
        tenantContext.SetTenantId(sub.TenantId);
        var now = DateTime.UtcNow;
        sub.Status = "Active";
        sub.GracePeriodEndsAtUtc = null;
        sub.UpdatedAtUtc = now;
        DateTime? periodStartUtc = null;
        DateTime? periodEndUtc = null;
        if (stripeInvoice.TryGetProperty("lines", out var lines) && lines.TryGetProperty("data", out var data) && data.ValueKind == JsonValueKind.Array && data.GetArrayLength() > 0)
        {
            var period = data[0].TryGetProperty("period", out var p) ? p : default;
            if (period.ValueKind == JsonValueKind.Object && period.TryGetProperty("start", out var start) && start.TryGetInt64(out var startUnix) && period.TryGetProperty("end", out var end) && end.TryGetInt64(out var endUnix))
            {
                periodStartUtc = DateTimeOffset.FromUnixTimeSeconds(startUnix).UtcDateTime;
                periodEndUtc = DateTimeOffset.FromUnixTimeSeconds(endUnix).UtcDateTime;
                sub.CurrentPeriodStartsAtUtc = periodStartUtc.Value;
                sub.CurrentPeriodEndsAtUtc = periodEndUtc.Value;
            }
        }

        var providerInvoiceId = stripeInvoice.TryGetProperty("id", out var stripeInvoiceId) ? stripeInvoiceId.GetString() : null;
        if (!string.IsNullOrWhiteSpace(providerInvoiceId) &&
            !await db.SubscriptionInvoices.IgnoreQueryFilters().AnyAsync(x => x.ProviderInvoiceId == providerInvoiceId, ct))
        {
            var plan = await db.SubscriptionPlans.SingleOrDefaultAsync(x => x.Id == sub.PlanId, ct)
                ?? throw new InvalidOperationException("Subscription plan is missing while creating the renewal invoice.");
            var currency = stripeInvoice.TryGetProperty("currency", out var currencyElement) ? currencyElement.GetString()?.ToUpperInvariant() : plan.Currency;
            if (!string.Equals(currency, plan.Currency, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Stripe renewal invoice currency does not match the subscription plan.");
            var factor = CurrencyMinorUnitFactor(plan.Currency);
            var total = stripeInvoice.TryGetProperty("amount_paid", out var paidElement) && paidElement.TryGetInt64(out var paidMinor) ? paidMinor / factor : 0m;
            var subtotal = stripeInvoice.TryGetProperty("subtotal", out var subtotalElement) && subtotalElement.TryGetInt64(out var subtotalMinor) ? subtotalMinor / factor : total;
            var tax = Math.Max(0m, total - subtotal);
            if (total <= 0m || subtotal < 0m || tax > total) throw new InvalidOperationException("Stripe renewal invoice amounts are invalid.");
            var renewal = await db.SubscriptionInvoices.IgnoreQueryFilters().SingleOrDefaultAsync(
                x => x.SubscriptionId == sub.Id && x.Status == "Pending" && x.ProviderInvoiceId == null, ct);
            if (renewal is null)
            {
                var providerNumber = stripeInvoice.TryGetProperty("number", out var numberElement) ? numberElement.GetString() : null;
                var invoiceNumber = string.IsNullOrWhiteSpace(providerNumber)
                    ? $"DS-{sub.TenantId:D4}-{now:yyyyMMdd}-{Guid.NewGuid():N}"[..34].ToUpperInvariant()
                    : $"T{sub.TenantId}-{providerNumber}";
                if (invoiceNumber.Length > 40) invoiceNumber = invoiceNumber[..40];
                renewal = new SubscriptionInvoice { TenantId = sub.TenantId, SubscriptionId = sub.Id,
                    InvoiceNumber = invoiceNumber, IssuedAtUtc = now, DueAtUtc = now };
                db.SubscriptionInvoices.Add(renewal);
            }
            renewal.ProviderInvoiceId = providerInvoiceId;
            renewal.Subtotal = subtotal;
            renewal.TaxAmount = tax;
            renewal.Total = total;
            renewal.Currency = plan.Currency;
            renewal.Status = "Paid";
            renewal.PaidAtUtc = now;
            await db.SaveChangesAsync(ct);
            var paymentIntent = stripeInvoice.TryGetProperty("payment_intent", out var pi) && pi.ValueKind == JsonValueKind.String ? pi.GetString() : providerInvoiceId;
            if (!await db.SubscriptionPayments.IgnoreQueryFilters().AnyAsync(x => x.TenantId == sub.TenantId && x.InvoiceId == renewal.Id && x.Provider == "Stripe", ct))
                db.SubscriptionPayments.Add(new SubscriptionPayment { TenantId = sub.TenantId, InvoiceId = renewal.Id,
                    Amount = total, Currency = plan.Currency, Provider = "Stripe", Status = "Confirmed",
                    ProviderReference = paymentIntent, Notes = "Subscription renewal confirmed by verified Stripe invoice webhook.",
                    CreatedAtUtc = now, ConfirmedAtUtc = now });
        }
    }

    private static string? ReadStripeSubscriptionId(JsonElement stripeInvoice)
    {
        if (stripeInvoice.TryGetProperty("subscription", out var legacy) && legacy.ValueKind == JsonValueKind.String) return legacy.GetString();
        if (stripeInvoice.TryGetProperty("parent", out var parent) && parent.TryGetProperty("subscription_details", out var details) && details.TryGetProperty("subscription", out var nested) && nested.ValueKind == JsonValueKind.String) return nested.GetString();
        return null;
    }

    private async Task ProcessInvoicePaymentFailed(JsonElement stripeInvoice, CancellationToken ct)
    {
        var stripeSubId = ReadStripeSubscriptionId(stripeInvoice);
        if (string.IsNullOrWhiteSpace(stripeSubId)) return;
        var sub = await db.TenantSubscriptions.IgnoreQueryFilters().SingleOrDefaultAsync(x => x.ProviderSubscriptionId == stripeSubId, ct);
        if (sub is null) return;
        tenantContext.SetTenantId(sub.TenantId);
        sub.Status = "PastDue";
        sub.GracePeriodEndsAtUtc = DateTime.UtcNow.AddDays(7);
        sub.UpdatedAtUtc = DateTime.UtcNow;
    }

    private async Task ProcessSubscriptionDeleted(JsonElement stripeSubscription, CancellationToken ct)
    {
        var stripeSubId = stripeSubscription.TryGetProperty("id", out var id) ? id.GetString() : null;
        var sub = await db.TenantSubscriptions.IgnoreQueryFilters().SingleOrDefaultAsync(x => x.ProviderSubscriptionId == stripeSubId, ct);
        if (sub is null) return;
        tenantContext.SetTenantId(sub.TenantId);
        sub.Status = "Cancelled";
        sub.GracePeriodEndsAtUtc = null;
        sub.CancelAtPeriodEnd = false;
        sub.CancelledAtUtc = DateTime.UtcNow;
        sub.UpdatedAtUtc = DateTime.UtcNow;
    }

    private static decimal CurrencyMinorUnitFactor(string currency) => currency.ToUpperInvariant() switch
    {
        "BIF" or "CLP" or "DJF" or "GNF" or "ISK" or "JPY" or "KMF" or "KRW" or "PYG" or "RWF" or "UGX" or "VND" or "VUV" or "XAF" or "XOF" or "XPF" => 1m,
        "BHD" or "JOD" or "KWD" or "OMR" or "TND" => 1000m,
        _ => 100m
    };

    private static bool TryMetadataInt(JsonElement element, string key, out int value)
    {
        value = 0;
        return element.TryGetProperty("metadata", out var metadata) && metadata.TryGetProperty(key, out var item) && int.TryParse(item.GetString(), NumberStyles.None, CultureInfo.InvariantCulture, out value);
    }

    private static bool VerifySignature(string payload, string header, string secret)
    {
        if (string.IsNullOrWhiteSpace(header)) return false;
        string? timestamp = null;
        var signatures = new List<string>();
        foreach (var part in header.Split(','))
        {
            var pair = part.Split('=', 2);
            if (pair.Length != 2) continue;
            if (pair[0] == "t") timestamp = pair[1];
            if (pair[0] == "v1") signatures.Add(pair[1]);
        }
        if (!long.TryParse(timestamp, out var unix) || Math.Abs(DateTimeOffset.UtcNow.ToUnixTimeSeconds() - unix) > 300 || signatures.Count == 0) return false;
        var signedPayload = Encoding.UTF8.GetBytes($"{timestamp}.{payload}");
        var expected = Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), signedPayload)).ToLowerInvariant();
        return signatures.Any(signature => CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(expected), Encoding.UTF8.GetBytes(signature.ToLowerInvariant())));
    }
}
