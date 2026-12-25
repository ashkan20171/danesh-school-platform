using System.Security.Claims;
using DaneshSchool.Domain.Entities;
using DaneshSchool.API.Services;
using DaneshSchool.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DaneshSchool.API.Controllers;

[ApiController]
[Route("api/communications")]
[Authorize]
public sealed class CommunicationsController(SchoolDbContext db, ExpoPushService push) : ControllerBase
{
    private int UserId => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;
    private string Role => User.FindFirstValue(ClaimTypes.Role) ?? "";

    [HttpGet("notifications")]
    public async Task<IActionResult> Notifications(CancellationToken ct)
    {
        var rows = await db.SchoolNotifications.AsNoTracking().Where(x => x.UserId == UserId)
            .OrderByDescending(x => x.CreatedAtUtc).Take(100)
            .Select(x => new { x.Id, x.Title, x.Body, x.Category, x.TargetUrl, x.CreatedAtUtc, x.ReadAtUtc }).ToListAsync(ct);
        return Ok(rows);
    }

    [HttpPost("notifications/{id:int}/read")]
    public async Task<IActionResult> MarkNotificationRead(int id, CancellationToken ct)
    {
        var item = await db.SchoolNotifications.SingleOrDefaultAsync(x => x.Id == id && x.UserId == UserId, ct);
        if (item is null) return NotFound();
        item.ReadAtUtc ??= DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpGet("messages")]
    public async Task<IActionResult> Messages(CancellationToken ct)
    {
        var rows = await db.SchoolMessages.AsNoTracking()
            .Where(x => x.RecipientUserId == UserId || x.SenderUserId == UserId)
            .OrderByDescending(x => x.CreatedAtUtc).Take(100)
            .Select(x => new { x.Id, x.SenderUserId, SenderName = x.Sender!.FullName, x.RecipientUserId, RecipientName = x.Recipient!.FullName, x.Subject, x.Body, x.CreatedAtUtc, x.ReadAtUtc, IsIncoming = x.RecipientUserId == UserId })
            .ToListAsync(ct);
        return Ok(rows);
    }

    [HttpGet("contacts")]
    public async Task<IActionResult> Contacts(CancellationToken ct)
    {
        var users = await db.Users.AsNoTracking().Where(x => x.IsActive && x.Id != UserId)
            .OrderBy(x => x.FullName).Select(x => new { x.Id, x.FullName, x.Role }).ToListAsync(ct);
        return Ok(users);
    }

    public sealed record SendMessageRequest(int RecipientUserId, string Subject, string Body);
    [HttpPost("messages")]
    public async Task<IActionResult> SendMessage(SendMessageRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Subject) || request.Subject.Trim().Length is < 2 or > 200 || string.IsNullOrWhiteSpace(request.Body) || request.Body.Trim().Length is < 2 or > 5000) return BadRequest(new { message = "Subject or body length is invalid." });
        var recipient = await db.Users.SingleOrDefaultAsync(x => x.Id == request.RecipientUserId && x.IsActive, ct);
        if (recipient is null || recipient.Id == UserId) return BadRequest(new { message = "Recipient is invalid." });
        var sender = await db.Users.SingleOrDefaultAsync(x => x.Id == UserId, ct);
        if (sender is null) return Unauthorized();
        var message = new SchoolMessage { SenderUserId = UserId, RecipientUserId = recipient.Id, Subject = request.Subject.Trim(), Body = request.Body.Trim() };
        db.SchoolMessages.Add(message);
        db.SchoolNotifications.Add(new SchoolNotification { UserId = recipient.Id, Title = "پیام جدید / New message", Body = $"{sender.FullName}: {message.Subject}", Category = "Message", TargetUrl = "/portal/communications" });
        await db.SaveChangesAsync(ct);
        await push.SendToUsersAsync([recipient.Id], "پیام جدید / New message", $"{sender.FullName}: {message.Subject}", "/portal/communications", ct);
        return Ok(new { message.Id });
    }

    [HttpPost("messages/{id:int}/read")]
    public async Task<IActionResult> MarkMessageRead(int id, CancellationToken ct)
    {
        var item = await db.SchoolMessages.SingleOrDefaultAsync(x => x.Id == id && x.RecipientUserId == UserId, ct);
        if (item is null) return NotFound();
        item.ReadAtUtc ??= DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return NoContent();
    }

    public sealed record AnnouncementRequest(string TitleFa, string TitleEn, string BodyFa, string BodyEn, string TargetRole, bool Publish);
    [HttpGet("announcements")]
    public async Task<IActionResult> Announcements(CancellationToken ct)
    {
        var query = db.SchoolAnnouncements.AsNoTracking().Where(x => x.IsPublished && (x.TargetRole == "All" || x.TargetRole == Role));
        var rows = await query.OrderByDescending(x => x.PublishedAtUtc).Take(100)
            .Select(x => new { x.Id, x.TitleFa, x.TitleEn, x.BodyFa, x.BodyEn, x.TargetRole, x.PublishedAtUtc }).ToListAsync(ct);
        return Ok(rows);
    }

    [HttpPost("announcements")]
    [Authorize(Roles = "Admin,Staff")]
    public async Task<IActionResult> CreateAnnouncement(AnnouncementRequest request, CancellationToken ct)
    {
        var allowed = new[] { "All", "Admin", "Staff", "Teacher", "Student", "Parent" };
        if (!allowed.Contains(request.TargetRole) || string.IsNullOrWhiteSpace(request.TitleFa) || string.IsNullOrWhiteSpace(request.TitleEn) || string.IsNullOrWhiteSpace(request.BodyFa) || string.IsNullOrWhiteSpace(request.BodyEn))
            return BadRequest(new { message = "Announcement fields are invalid." });
        var item = new SchoolAnnouncement { CreatedByUserId = UserId, TitleFa = request.TitleFa.Trim(), TitleEn = request.TitleEn.Trim(), BodyFa = request.BodyFa.Trim(), BodyEn = request.BodyEn.Trim(), TargetRole = request.TargetRole, IsPublished = request.Publish, PublishedAtUtc = request.Publish ? DateTime.UtcNow : null };
        db.SchoolAnnouncements.Add(item);
        var recipientIds = new List<int>();
        if (item.IsPublished)
        {
            recipientIds = await db.Users.Where(x => x.IsActive && (item.TargetRole == "All" || x.Role == item.TargetRole)).Select(x => x.Id).ToListAsync(ct);
            foreach (var recipientId in recipientIds)
                db.SchoolNotifications.Add(new SchoolNotification { UserId = recipientId, Title = item.TitleFa, Body = item.BodyFa, Category = "Announcement", TargetUrl = "/portal/communications" });
        }
        await db.SaveChangesAsync(ct);
        if (item.IsPublished)
            await push.SendToUsersAsync(recipientIds, item.TitleFa, item.BodyFa, "/portal/communications", ct);
        return Ok(new { item.Id });
    }
}
