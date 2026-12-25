using System.Security.Claims;
using DaneshSchool.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace DaneshSchool.API.Services;

public sealed class AuditSaveChangesInterceptor(IHttpContextAccessor accessor) : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        AddAuditEntries(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        AddAuditEntries(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private void AddAuditEntries(DbContext? context)
    {
        if (context is null) return;
        var http = accessor.HttpContext;
        var actorValue = http?.User.FindFirstValue(ClaimTypes.NameIdentifier);
        int? actorId = int.TryParse(actorValue, out var parsed) ? parsed : null;
        var entries = context.ChangeTracker.Entries()
            .Where(e => e.Entity is not AuditLog && (e.State == EntityState.Added || e.State == EntityState.Modified || e.State == EntityState.Deleted))
            .ToList();

        foreach (var entry in entries)
        {
            var key = entry.Properties.FirstOrDefault(p => p.Metadata.IsPrimaryKey())?.CurrentValue?.ToString() ?? "pending";
            var fields = entry.State == EntityState.Modified
                ? entry.Properties.Where(p => p.IsModified).Select(p => p.Metadata.Name)
                : entry.Properties.Select(p => p.Metadata.Name);
            var safeFields = fields.Where(name => !name.Contains("Password", StringComparison.OrdinalIgnoreCase)
                && !name.Contains("Token", StringComparison.OrdinalIgnoreCase)
                && !name.Contains("Secret", StringComparison.OrdinalIgnoreCase));
            context.Set<AuditLog>().Add(new AuditLog
            {
                ActorUserId = actorId,
                Action = entry.State.ToString(),
                EntityName = entry.Metadata.ClrType.Name,
                EntityKey = key.Length > 100 ? key[..100] : key,
                ChangedFields = string.Join(',', safeFields.Take(80)),
                RequestPath = http?.Request.Path.Value,
                HttpMethod = http?.Request.Method,
                IpAddress = http?.Connection.RemoteIpAddress?.ToString(),
                TraceId = http?.TraceIdentifier,
                CreatedAtUtc = DateTime.UtcNow,
                TenantId = context is DaneshSchool.Infrastructure.Persistence.SchoolDbContext schoolDb ? schoolDb.CurrentTenantId : 1
            });
        }
    }
}
