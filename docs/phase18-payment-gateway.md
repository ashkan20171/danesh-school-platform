# Phase 18 — Stripe Checkout, Webhooks & Subscription Lifecycle

## Delivered

- Hosted Stripe Checkout for recurring monthly and annual school plans.
- Stripe subscription checkout uses server-created line items; the browser never receives a secret key.
- Billing address collection, tax-ID collection and Stripe Automatic Tax are requested at checkout. Automatic Tax requires the Stripe account to be configured and eligible for the selected currency/country.
- Checkout URLs and expiration are stored on the invoice; an unexpired session is reused, and each new attempt gets a unique Stripe idempotency key.
- Signed webhook verification (`Stripe-Signature`, HMAC-SHA256, 5-minute timestamp tolerance).
- Webhook event ledger with a unique `(Provider, EventId)` key and transactional processing.
- `checkout.session.completed` and `checkout.session.async_payment_succeeded` activate the paid subscription and record the payment.
- `invoice.payment_failed` marks a known Stripe subscription `PastDue`.
- `customer.subscription.deleted` marks the local subscription cancelled.
- Admin cancellation requests are forwarded to Stripe with `cancel_at_period_end=true` before local state is updated.
- `invoice.payment_succeeded` renews the local period dates and restores an existing `PastDue` subscription to `Active`.
- The subscription UI redirects to Stripe-hosted checkout and returns to the school subscription page.

## Configuration

Configure these values through a secret manager or environment variables; never commit live secrets:

```env
STRIPE_SECRET_KEY=sk_test_... or sk_live_...
STRIPE_WEBHOOK_SECRET=whsec_...
STRIPE_SUCCESS_URL=https://your-school-domain.example/admin/subscription
STRIPE_CANCEL_URL=https://your-school-domain.example/admin/subscription
```

Register `POST https://your-api-domain.example/api/webhooks/stripe` in Stripe and subscribe at minimum to:

- `checkout.session.completed`
- `checkout.session.async_payment_succeeded`
- `invoice.payment_succeeded`
- `invoice.payment_failed`
- `customer.subscription.deleted`

Use Stripe test mode first. Configure Automatic Tax, business details, tax registrations and allowed tax-ID types in the Stripe Dashboard before enabling live checkout. Automatic Tax is not a substitute for jurisdiction-specific accounting/legal review. The application stores the tax amount returned by Checkout; legal invoice numbering, mandatory seller/customer address fields, VAT reporting and country-specific e-invoicing are not certified by this release.

## Flow

1. An Admin creates a pending subscription and invoice through `POST /api/saas/subscribe`.
2. The browser requests `POST /api/saas/invoices/{invoiceId}/checkout`.
3. The API creates a Stripe-hosted recurring Checkout Session and returns its URL.
4. Stripe sends a signed webhook to `/api/webhooks/stripe`.
5. The API verifies the signature, checks the invoice/tenant metadata, writes a payment record and activates the subscription transactionally.

If checkout creation fails, the pending invoice remains available; retry the checkout endpoint rather than creating another subscription request.

## Migration

- Existing Phase 17 SQL Server database: back up, then run `database/phase18-migration.sql` exactly once.
- Fresh database created from the Phase 18 EF model: do not run the migration again.

## Security and operations

- The webhook endpoint is anonymous by design; authenticity is established with Stripe's signature, timestamp tolerance and signing secret.
- Do not expose `Stripe:SecretKey` or `Stripe:WebhookSecret` to React/mobile clients.
- Configure the reverse proxy to preserve the raw request body and forward the `Stripe-Signature` header.
- Monitor failed webhook deliveries and Stripe Dashboard retries. Processing failures return HTTP 500 so Stripe can retry; duplicate event IDs are acknowledged without replaying business effects.
- Test successful payment, declined payment, expired Checkout Session, webhook retry, duplicate delivery, cancellation and cross-tenant invoice metadata mismatch before production.

## Known limitations

- This phase implements Stripe as the first provider; other providers require their own checkout and signature adapters.
- Automatic Tax must be enabled and configured in Stripe; this code does not calculate VAT independently.
- Renewal payment success events update the local subscription period but do not yet create a new local invoice/payment ledger row for every billing cycle. Configure and verify recurring invoice reconciliation before relying on subscription renewal accounting.
- Refunds, disputes, customer portal, payment-method updates and automated grace-period suspension are not included.
- PDF legal invoice generation and jurisdiction-specific VAT/e-invoicing remain separate work.
