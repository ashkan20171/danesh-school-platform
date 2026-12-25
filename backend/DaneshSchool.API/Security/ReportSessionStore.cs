using System.Security.Claims;
using Microsoft.Extensions.Caching.Memory;

namespace DaneshSchool.API.Security;

public sealed class ReportSessionStore(IMemoryCache cache)
{
    public void Store(string token, string userId, string role)
        => cache.Set(Key(token), (userId, role), new MemoryCacheEntryOptions { SlidingExpiration = TimeSpan.FromMinutes(5), AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(30) });

    public bool TryGet(string? token, out ClaimsPrincipal principal)
    {
        principal = new ClaimsPrincipal(new ClaimsIdentity());
        if (string.IsNullOrWhiteSpace(token) || !cache.TryGetValue<(string UserId, string Role)>(Key(token), out var session))
            return false;
        var claims = new[] {
            new Claim(ClaimTypes.NameIdentifier, session.UserId),
            new Claim(ClaimTypes.Role, session.Role)
        };
        principal = new ClaimsPrincipal(new ClaimsIdentity(claims, "ReportSession"));
        return true;
    }

    private static string Key(string token) => "report-session:" + Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(token)));
}
