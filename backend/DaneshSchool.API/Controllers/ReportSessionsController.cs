using System.Security.Cryptography;
using System.Text;
using DaneshSchool.API.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DaneshSchool.API.Controllers;

[ApiController, Route("api/reports/session"), Authorize]
[PermissionAuthorize("reports.view")]
public sealed class ReportSessionsController(ReportSessionStore sessions) : ControllerBase
{
    [HttpPost]
    public IActionResult Create()
    {
        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        var role = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value;
        if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(role)) return Unauthorized();
        var token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(36)).TrimEnd('=').Replace('+','-').Replace('/','_');
        sessions.Store(token, userId, role);
        return Ok(new { token, expiresInSeconds = 300 });
    }
}
