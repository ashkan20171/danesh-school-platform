using System.Security.Claims;
using DaneshSchool.Domain.Entities;
using DaneshSchool.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DaneshSchool.API.Controllers;

[ApiController, Route("api/mobile/devices"), Authorize]
public sealed class MobileDevicesController(SchoolDbContext db) : ControllerBase
{
    private int UserId => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

    public sealed record RegisterDeviceRequest(string ExpoPushToken, string Platform, string? DeviceName);

    [HttpPut]
    public async Task<IActionResult> Register(RegisterDeviceRequest request, CancellationToken ct)
    {
        var token = request.ExpoPushToken?.Trim() ?? "";
        if (token.Length is < 20 or > 200 || !token.StartsWith("ExponentPushToken[", StringComparison.Ordinal) && !token.StartsWith("ExpoPushToken[", StringComparison.Ordinal))
            return BadRequest(new { message = "A valid Expo push token is required." });
        var platform = (request.Platform ?? "unknown").Trim().ToLowerInvariant();
        if (platform is not ("ios" or "android")) return BadRequest(new { message = "Platform must be ios or android." });

        var device = await db.MobileDevices.SingleOrDefaultAsync(x => x.ExpoPushToken == token, ct);
        if (device is null)
        {
            device = new MobileDevice { UserId = UserId, ExpoPushToken = token, Platform = platform, DeviceName = request.DeviceName?.Trim(), LastSeenAtUtc = DateTime.UtcNow };
            db.MobileDevices.Add(device);
        }
        else
        {
            device.UserId = UserId;
            device.Platform = platform;
            device.DeviceName = request.DeviceName?.Trim();
            device.LastSeenAtUtc = DateTime.UtcNow;
            device.RevokedAtUtc = null;
        }
        await db.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpDelete]
    public async Task<IActionResult> Revoke([FromQuery] string expoPushToken, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(expoPushToken)) return BadRequest(new { message = "Push token is required." });
        var device = await db.MobileDevices.SingleOrDefaultAsync(x => x.UserId == UserId && x.ExpoPushToken == expoPushToken, ct);
        if (device is null) return NoContent();
        device.RevokedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return NoContent();
    }
}
