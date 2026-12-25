using System.Security.Claims;
using DaneshSchool.API.Services;
using DaneshSchool.Domain.Entities;
using DaneshSchool.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DaneshSchool.API.Controllers;

[ApiController, Route("api/mobile/push"), Authorize(Roles = "Admin,Staff")]
public sealed class MobilePushController(SchoolDbContext db, ExpoPushService push) : ControllerBase
{
    public sealed record BroadcastRequest(string Title, string Body, string TargetRole = "All", string? TargetUrl = null);

    [HttpPost("broadcast")]
    public async Task<IActionResult> Broadcast(BroadcastRequest request, CancellationToken ct)
    {
        var roles = new[] { "All", "Admin", "Staff", "Teacher", "Student", "Parent" };
        if (string.IsNullOrWhiteSpace(request.Title) || request.Title.Trim().Length > 120 ||
            string.IsNullOrWhiteSpace(request.Body) || request.Body.Trim().Length > 1000 || !roles.Contains(request.TargetRole))
            return BadRequest(new { message = "Broadcast title, body or target role is invalid." });

        var users = await db.Users.Where(x => x.IsActive && (request.TargetRole == "All" || x.Role == request.TargetRole))
            .Select(x => x.Id).ToListAsync(ct);
        var title = request.Title.Trim();
        var body = request.Body.Trim();
        var targetUrl = string.IsNullOrWhiteSpace(request.TargetUrl) ? "/portal" : request.TargetUrl.Trim();
        foreach (var userId in users)
            db.SchoolNotifications.Add(new SchoolNotification { UserId = userId, Title = title, Body = body, Category = "MobileBroadcast", TargetUrl = targetUrl });
        await db.SaveChangesAsync(ct);
        var sent = await push.SendToUsersAsync(users, title, body, targetUrl, ct);
        return Ok(new { recipients = users.Count, pushTicketsAccepted = sent, message = "In-app notifications were saved; push delivery depends on registered devices." });
    }
}
