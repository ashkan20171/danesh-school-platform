using System.Security.Claims;
using DaneshSchool.Domain.Entities;
using DaneshSchool.API.Services;
using DaneshSchool.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DaneshSchool.API.Controllers;

[ApiController, Route("api/calendar"), Authorize]
public sealed class CalendarController(SchoolDbContext db, ExpoPushService push) : ControllerBase
{
    private int UserId => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;
    private string Role => User.FindFirstValue(ClaimTypes.Role) ?? "";
    private static readonly string[] Categories = ["Academic", "Exam", "Meeting", "Holiday", "Event", "Teacher"];
    private static readonly string[] Audiences = ["All", "Admin", "Staff", "Teacher", "Student", "Parent"];

    public sealed record EventRequest(string TitleFa, string TitleEn, string? DescriptionFa, string? DescriptionEn,
        string Category, DateTime StartsAtUtc, DateTime EndsAtUtc, string? Location, string TargetRole, bool IsPublished = true);

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] DateTime? from, [FromQuery] DateTime? to, CancellationToken ct)
    {
        var start = DateTime.SpecifyKind(from ?? DateTime.UtcNow.AddMonths(-1), DateTimeKind.Utc);
        var end = DateTime.SpecifyKind(to ?? DateTime.UtcNow.AddMonths(3), DateTimeKind.Utc);
        if (end <= start || (end - start).TotalDays > 400) return BadRequest(new { message = "Invalid calendar range; maximum range is 400 days." });
        var rows = await db.SchoolCalendarEvents.AsNoTracking()
            .Where(x => x.IsPublished && x.EndsAtUtc >= start && x.StartsAtUtc <= end && (Role == "Admin" || Role == "Staff" || x.TargetRole == "All" || x.TargetRole == Role))
            .OrderBy(x => x.StartsAtUtc).Select(x => new { x.Id, x.TitleFa, x.TitleEn, x.DescriptionFa, x.DescriptionEn,
                x.Category, x.StartsAtUtc, x.EndsAtUtc, x.Location, x.TargetRole, x.CreatedByUserId })
            .ToListAsync(ct);
        return Ok(rows);
    }

    [HttpPost, Authorize(Roles = "Admin,Staff,Teacher")]
    public async Task<IActionResult> Create(EventRequest request, CancellationToken ct)
    {
        if (!Valid(request)) return BadRequest(new { message = "Event details are invalid." });
        if (Role == "Teacher" && request.TargetRole != "Teacher") return Forbid();
        var item = new SchoolCalendarEvent { TitleFa = request.TitleFa.Trim(), TitleEn = request.TitleEn.Trim(),
            DescriptionFa = request.DescriptionFa?.Trim() ?? "", DescriptionEn = request.DescriptionEn?.Trim() ?? "",
            Category = request.Category, StartsAtUtc = DateTime.SpecifyKind(request.StartsAtUtc, DateTimeKind.Utc),
            EndsAtUtc = DateTime.SpecifyKind(request.EndsAtUtc, DateTimeKind.Utc), Location = request.Location?.Trim(),
            TargetRole = request.TargetRole, IsPublished = request.IsPublished, CreatedByUserId = UserId };
        db.SchoolCalendarEvents.Add(item);
        if (item.IsPublished)
        {
            var ids = await db.Users.Where(u => u.IsActive && (item.TargetRole == "All" || u.Role == item.TargetRole)).Select(u => u.Id).ToListAsync(ct);
            foreach (var id in ids) db.SchoolNotifications.Add(new SchoolNotification { UserId = id,
                Title = item.TitleFa, Body = $"{item.StartsAtUtc:yyyy-MM-dd HH:mm} · {item.Location}", Category = "Calendar", TargetUrl = "/portal/calendar" });
        }
        await db.SaveChangesAsync(ct);
        if (item.IsPublished)
        {
            var recipientIds = await db.Users.Where(u => u.IsActive && (item.TargetRole == "All" || u.Role == item.TargetRole)).Select(u => u.Id).ToListAsync(ct);
            await push.SendToUsersAsync(recipientIds, item.TitleFa, $"{item.StartsAtUtc:yyyy-MM-dd HH:mm} · {item.Location}", "/portal/calendar", ct);
        }
        return Created($"/api/calendar/{item.Id}", new { item.Id });
    }

    [HttpPut("{id:int}"), Authorize(Roles = "Admin,Staff,Teacher")]
    public async Task<IActionResult> Update(int id, EventRequest request, CancellationToken ct)
    {
        if (!Valid(request)) return BadRequest(new { message = "Event details are invalid." });
        var item = await db.SchoolCalendarEvents.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (item is null) return NotFound();
        if (Role == "Teacher" && (item.CreatedByUserId != UserId || request.TargetRole != "Teacher")) return Forbid();
        item.TitleFa = request.TitleFa.Trim(); item.TitleEn = request.TitleEn.Trim();
        item.DescriptionFa = request.DescriptionFa?.Trim() ?? ""; item.DescriptionEn = request.DescriptionEn?.Trim() ?? "";
        item.Category = request.Category; item.StartsAtUtc = DateTime.SpecifyKind(request.StartsAtUtc, DateTimeKind.Utc);
        item.EndsAtUtc = DateTime.SpecifyKind(request.EndsAtUtc, DateTimeKind.Utc); item.Location = request.Location?.Trim();
        item.TargetRole = request.TargetRole; item.IsPublished = request.IsPublished; item.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct); return NoContent();
    }

    [HttpDelete("{id:int}"), Authorize(Roles = "Admin,Staff,Teacher")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var item = await db.SchoolCalendarEvents.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (item is null) return NotFound();
        if (Role == "Teacher" && item.CreatedByUserId != UserId) return Forbid();
        db.SchoolCalendarEvents.Remove(item); await db.SaveChangesAsync(ct); return NoContent();
    }

    private bool Valid(EventRequest r) => !string.IsNullOrWhiteSpace(r.TitleFa) && r.TitleFa.Trim().Length <= 200 &&
        !string.IsNullOrWhiteSpace(r.TitleEn) && r.TitleEn.Trim().Length <= 200 && Categories.Contains(r.Category) &&
        Audiences.Contains(r.TargetRole) && r.EndsAtUtc > r.StartsAtUtc && (r.EndsAtUtc - r.StartsAtUtc).TotalDays <= 31 &&
        (r.Location?.Length ?? 0) <= 200;
}
