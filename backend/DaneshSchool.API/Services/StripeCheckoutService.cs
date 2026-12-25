using System.Globalization;
using System.Net.Http.Headers;
using System.Text.Json;
using DaneshSchool.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using DaneshSchool.Infrastructure.Persistence;

namespace DaneshSchool.API.Services;

public sealed class StripeCheckoutService(IHttpClientFactory clients, IConfiguration configuration)
{
    public async Task<StripeCheckoutSession> CreateSubscriptionCheckoutAsync(TenantSubscription subscription, SubscriptionInvoice invoice, SubscriptionPlan plan, int tenantId, CancellationToken ct)
    {
        var secret = configuration["Stripe:SecretKey"] ?? Environment.GetEnvironmentVariable("STRIPE_SECRET_KEY");
        if (string.IsNullOrWhiteSpace(secret)) throw new InvalidOperationException("Stripe is not configured. Set Stripe:SecretKey / STRIPE_SECRET_KEY.");
        var success = configuration["Stripe:SuccessUrl"] ?? Environment.GetEnvironmentVariable("STRIPE_SUCCESS_URL");
        var cancel = configuration["Stripe:CancelUrl"] ?? Environment.GetEnvironmentVariable("STRIPE_CANCEL_URL");
        if (!Uri.TryCreate(success, UriKind.Absolute, out var successUri) || successUri.Scheme != Uri.UriSchemeHttps ||
            !Uri.TryCreate(cancel, UriKind.Absolute, out var cancelUri) || cancelUri.Scheme != Uri.UriSchemeHttps)
            throw new InvalidOperationException("Stripe success and cancel URLs must be absolute HTTPS URLs.");

        var client = clients.CreateClient("Stripe");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", secret);
        var interval = subscription.BillingCycle == "Annual" ? "year" : "month";
        var minorUnitFactor = CurrencyMinorUnitFactor(invoice.Currency);
        var amountMinor = decimal.ToInt64(decimal.Round(invoice.Subtotal * minorUnitFactor, 0, MidpointRounding.AwayFromZero));
        if (amountMinor < 50) throw new InvalidOperationException("Stripe Checkout requires an invoice amount of at least 0.50 in the selected currency.");
        var form = new Dictionary<string, string>
        {
            ["mode"] = "subscription",
            ["success_url"] = success + (success.Contains('?') ? "&" : "?") + "checkout=success&session_id={CHECKOUT_SESSION_ID}",
            ["cancel_url"] = cancel,
            ["line_items[0][quantity]"] = "1",
            ["line_items[0][price_data][currency]"] = invoice.Currency.ToLowerInvariant(),
            ["line_items[0][price_data][unit_amount]"] = amountMinor.ToString(CultureInfo.InvariantCulture),
            ["line_items[0][price_data][tax_behavior]"] = "exclusive",
            ["line_items[0][price_data][recurring][interval]"] = interval,
            ["line_items[0][price_data][product_data][name]"] = $"Danesh School — {plan.NameEn} ({invoice.InvoiceNumber})",
            ["client_reference_id"] = invoice.Id.ToString(CultureInfo.InvariantCulture),
            ["metadata[tenantId]"] = tenantId.ToString(CultureInfo.InvariantCulture),
            ["metadata[invoiceId]"] = invoice.Id.ToString(CultureInfo.InvariantCulture),
            ["subscription_data[metadata][tenantId]"] = tenantId.ToString(CultureInfo.InvariantCulture),
            ["subscription_data[metadata][invoiceId]"] = invoice.Id.ToString(CultureInfo.InvariantCulture),
            ["billing_address_collection"] = "required",
            ["tax_id_collection[enabled]"] = "true",
            ["automatic_tax[enabled]"] = "true"
        };
        using var request = new HttpRequestMessage(HttpMethod.Post, "v1/checkout/sessions") { Content = new FormUrlEncodedContent(form) };
        request.Headers.TryAddWithoutValidation("Idempotency-Key", $"danesh-invoice-{invoice.Id}-{Guid.NewGuid():N}");
        using var response = await client.SendAsync(request, ct);
        var json = await response.Content.ReadAsStringAsync(ct);
        if (!response.IsSuccessStatusCode)
        {
            string message = "Stripe could not create a checkout session.";
            try { using var doc = JsonDocument.Parse(json); message = doc.RootElement.GetProperty("error").GetProperty("message").GetString() ?? message; } catch { }
            throw new InvalidOperationException(message);
        }
        using var result = JsonDocument.Parse(json);
        var root = result.RootElement;
        var url = root.GetProperty("url").GetString() ?? throw new InvalidOperationException("Stripe did not return a checkout URL.");
        var sessionId = root.GetProperty("id").GetString() ?? throw new InvalidOperationException("Stripe did not return a checkout session ID.");
        var expires = root.TryGetProperty("expires_at", out var expiresAt) && expiresAt.TryGetInt64(out var unix) ? DateTimeOffset.FromUnixTimeSeconds(unix).UtcDateTime : DateTime.UtcNow.AddHours(24);
        return new StripeCheckoutSession(sessionId, url, expires);
    }

    public async Task CancelAtPeriodEndAsync(string stripeSubscriptionId, CancellationToken ct)
    {
        var secret = configuration["Stripe:SecretKey"] ?? Environment.GetEnvironmentVariable("STRIPE_SECRET_KEY");
        if (string.IsNullOrWhiteSpace(secret)) throw new InvalidOperationException("Stripe is not configured.");
        var client = clients.CreateClient("Stripe");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", secret);
        using var request = new HttpRequestMessage(HttpMethod.Post, $"v1/subscriptions/{Uri.EscapeDataString(stripeSubscriptionId)}")
        { Content = new FormUrlEncodedContent(new Dictionary<string, string> { ["cancel_at_period_end"] = "true" }) };
        using var response = await client.SendAsync(request, ct);
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(ct);
            throw new HttpRequestException($"Stripe could not schedule cancellation (HTTP {(int)response.StatusCode}). {body}");
        }
    }

    private static decimal CurrencyMinorUnitFactor(string currency) => currency.ToUpperInvariant() switch
    {
        "BIF" or "CLP" or "DJF" or "GNF" or "ISK" or "JPY" or "KMF" or "KRW" or "PYG" or "RWF" or "UGX" or "VND" or "VUV" or "XAF" or "XOF" or "XPF" => 1m,
        "BHD" or "JOD" or "KWD" or "OMR" or "TND" => 1000m,
        _ => 100m
    };
}

public sealed record StripeCheckoutSession(string SessionId, string Url, DateTime ExpiresAtUtc);
