using DaneshSchool.API.Security;
using DaneshSchool.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DaneshSchool.API.Controllers;

[ApiController, Route("api/admin/audit"), Authorize]
[PermissionAuthorize("audit.view")]
public sealed class AuditController(SchoolDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] int page = 1, [FromQuery] int pageSize = 50, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var query = db.AuditLogs.AsNoTracking().OrderByDescending(x => x.CreatedAtUtc);
        var total = await query.CountAsync(ct);
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize)
            .Select(x => new { x.Id, x.CreatedAtUtc, x.ActorUserId, x.Action, x.EntityName, x.EntityKey, x.ChangedFields, x.RequestPath, x.HttpMethod, x.IpAddress, x.TraceId })
            .ToListAsync(ct);
        return Ok(new { page, pageSize, total, items });
    }
}
