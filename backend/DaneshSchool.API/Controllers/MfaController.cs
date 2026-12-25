using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using DaneshSchool.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;

namespace DaneshSchool.API.Controllers;

[ApiController, Route("api/auth/mfa"), Authorize]
public sealed class MfaController(SchoolDbContext db, IDataProtectionProvider protection) : ControllerBase
{
    private readonly IDataProtector _protector = protection.CreateProtector("DaneshSchool.MFA.TOTP.v1");
    private int UserId => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;
    private readonly PasswordHasher<DaneshSchool.Domain.Entities.SchoolUser> _hasher = new();
    public sealed record CodeRequest(string Code);
    public sealed record EnrollRequest(string CurrentPassword);

    [HttpGet("status")]
    public async Task<IActionResult> Status(CancellationToken ct)
    {
        var enabled = await db.Users.Where(x => x.Id == UserId).Select(x => x.MfaEnabled).SingleOrDefaultAsync(ct);
        return Ok(new { enabled });
    }

    [HttpPost("enroll")]
    public async Task<IActionResult> Enroll(EnrollRequest request, CancellationToken ct)
    {
        var user = await db.Users.SingleOrDefaultAsync(x => x.Id == UserId, ct);
        if (user is null) return Unauthorized();
        if (user.MfaEnabled) return Conflict(new { message = "MFA is already enabled. Disable it with a valid authenticator code before re-enrolling." });
        if (_hasher.VerifyHashedPassword(user, user.PasswordHash, request.CurrentPassword) == PasswordVerificationResult.Failed)
            return BadRequest(new { message = "Current password is incorrect." });
        var secret = RandomNumberGenerator.GetBytes(20);
        var base32 = Base32Encode(secret);
        user.MfaSecretProtected = _protector.Protect(base32);
        user.MfaEnabled = false;
        user.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        var label = Uri.EscapeDataString($"Danesh School:{user.Email}");
        var issuer = Uri.EscapeDataString("Danesh School");
        var uri = $"otpauth://totp/{label}?secret={base32}&issuer={issuer}&algorithm=SHA1&digits=6&period=30";
        return Ok(new { secret = base32, otpauthUri = uri, message = "Save this secret in an authenticator app, then confirm with a current code." });
    }

    [HttpPost("confirm")]
    public async Task<IActionResult> Confirm(CodeRequest request, CancellationToken ct)
    {
        var user = await db.Users.SingleOrDefaultAsync(x => x.Id == UserId, ct);
        if (user?.MfaSecretProtected is null) return BadRequest(new { message = "Start MFA enrollment first." });
        if (!MfaControllerCodeVerifier.TryVerify(_protector.Unprotect(user.MfaSecretProtected), request.Code, out var usedStep)) return BadRequest(new { message = "Invalid authenticator code." });
        user.MfaLastUsedStep = usedStep;
        user.MfaEnabled = true;
        user.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return Ok(new { enabled = true });
    }

    [HttpPost("disable")]
    public async Task<IActionResult> Disable(CodeRequest request, CancellationToken ct)
    {
        var user = await db.Users.SingleOrDefaultAsync(x => x.Id == UserId, ct);
        if (user?.MfaEnabled != true || user.MfaSecretProtected is null) return BadRequest(new { message = "MFA is not enabled." });
        if (!MfaControllerCodeVerifier.TryVerify(_protector.Unprotect(user.MfaSecretProtected), request.Code, out var usedStep) || usedStep <= (user.MfaLastUsedStep ?? -1)) return BadRequest(new { message = "Invalid or already-used authenticator code." });
        user.MfaLastUsedStep = usedStep;
        user.MfaEnabled = false;
        user.MfaSecretProtected = null;
        user.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return Ok(new { enabled = false });
    }

    private static string Base32Encode(byte[] data)
    {
        const string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
        var output = new StringBuilder(); var buffer = 0; var bits = 0;
        foreach (var value in data) { buffer = (buffer << 8) | value; bits += 8; while (bits >= 5) { output.Append(alphabet[(buffer >> (bits - 5)) & 31]); bits -= 5; } }
        if (bits > 0) output.Append(alphabet[(buffer << (5 - bits)) & 31]);
        return output.ToString();
    }


}


public static class MfaControllerCodeVerifier
{
    public static bool Verify(string secret, string? code) => TryVerify(secret, code, out _);

    public static bool TryVerify(string secret, string? code, out long matchedStep)
    {
        matchedStep = -1;
        if (code is null || code.Length != 6 || !code.All(char.IsDigit)) return false;
        var alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567"; var bytes = new List<byte>(); var buffer = 0; var bits = 0;
        foreach (var c in secret.TrimEnd('=').ToUpperInvariant()) { var index = alphabet.IndexOf(c); if (index < 0) return false; buffer = (buffer << 5) | index; bits += 5; if (bits >= 8) { bytes.Add((byte)(buffer >> (bits - 8))); bits -= 8; } }
        var key = bytes.ToArray(); var step = DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 30;
        for (var drift = -1; drift <= 1; drift++) { var candidateStep = step + drift; var counter = BitConverter.GetBytes(System.Net.IPAddress.HostToNetworkOrder(candidateStep)); var hash = HMACSHA1.HashData(key, counter); var offset = hash[^1] & 15; var binary = ((hash[offset] & 127) << 24) | ((hash[offset + 1] & 255) << 16) | ((hash[offset + 2] & 255) << 8) | (hash[offset + 3] & 255); var expected = Encoding.ASCII.GetBytes((binary % 1000000).ToString("D6")); var supplied = Encoding.ASCII.GetBytes(code); if (CryptographicOperations.FixedTimeEquals(expected, supplied)) { matchedStep = candidateStep; return true; } }
        return false;
    }
}
