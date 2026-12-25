using System.Data;
using DaneshSchool.API.Services;
using DaneshSchool.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Stimulsoft.Report.React;

namespace DaneshSchool.API.Controllers;

[ApiController]
[Route("api/saas/platform/finance/reports")]
[Authorize(Roles = "PlatformAdmin")]
public sealed class SaasFinanceReportsController(SchoolDbContext db, ReportFactory factory) : Controller
{
    [HttpPost("invoices")]
    public async Task<IActionResult> InvoiceRegister(CancellationToken ct)
    {
        var rows = await db.SubscriptionInvoices.IgnoreQueryFilters().AsNoTracking()
            .OrderByDescending(x => x.IssuedAtUtc).Take(5000)
            .Select(x => new { x.TenantId, x.InvoiceNumber, x.Subtotal, x.TaxAmount, x.Total, x.Currency, x.Status, x.IssuedAtUtc, x.PaidAtUtc })
            .ToListAsync(ct);
        var table = new DataTable("SubscriptionInvoices");
        foreach (var column in new[] { "TenantId", "InvoiceNumber", "Subtotal", "Tax", "Total", "Currency", "Status", "IssuedAt", "PaidAt" }) table.Columns.Add(column, typeof(string));
        foreach (var row in rows) table.Rows.Add(row.TenantId.ToString(), row.InvoiceNumber, row.Subtotal.ToString("0.00"), row.TaxAmount.ToString("0.00"), row.Total.ToString("0.00"), row.Currency, row.Status, row.IssuedAtUtc.ToString("yyyy-MM-dd"), row.PaidAtUtc?.ToString("yyyy-MM-dd") ?? "");
        var report = factory.Create("Subscription Invoice Register / دفتر فاکتورهای اشتراک", table,
        [ ("Tenant", "TenantId", 0.8), ("Invoice", "InvoiceNumber", 1.5), ("Subtotal", "Subtotal", 1.0), ("Tax", "Tax", 0.8), ("Total", "Total", 1.0), ("Currency", "Currency", 0.8), ("Status", "Status", 1.0), ("Issued", "IssuedAt", 1.0), ("Paid", "PaidAt", 1.0) ]);
        return StiReactViewer.GetReportResult(this, report);
    }
}
