using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using DaneshSchool.Application.Contracts;
using DaneshSchool.Domain.Entities;
using DaneshSchool.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace DaneshSchool.API.Controllers;

[ApiController, Route("api/auth")]
public sealed class AuthController(SchoolDbContext db, IConfiguration config, ITenantContext tenantContext) : ControllerBase
{
    private readonly PasswordHasher<SchoolUser> _hasher = new();

    [HttpPost("login"), Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("auth-login")]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request)
    {
        var tenantSlug = string.IsNullOrWhiteSpace(request.TenantSlug) ? "danesh-school" : request.TenantSlug.Trim().ToLowerInvariant();
        var tenant = await db.Tenants.SingleOrDefaultAsync(x => x.Slug == tenantSlug && x.Status == "Active");
        if (tenant is null) return Unauthorized(new { message = "School workspace was not found or is inactive." });
        tenantContext.SetTenantId(tenant.Id);
        var user = await db.Users.IgnoreQueryFilters().SingleOrDefaultAsync(x => x.TenantId == tenant.Id && x.Email == request.Email.Trim().ToLowerInvariant());
        if (user is null || !user.IsActive || _hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password) == PasswordVerificationResult.Failed)
            return Unauthorized(new { message = "ایمیل یا گذرواژه صحیح نیست." });
        if (user.MfaEnabled)
        {
            if (string.IsNullOrWhiteSpace(request.MfaCode)) return Unauthorized(new { mfaRequired = true, message = "Authenticator code is required." });
            var protector = HttpContext.RequestServices.GetRequiredService<Microsoft.AspNetCore.DataProtection.IDataProtectionProvider>().CreateProtector("DaneshSchool.MFA.TOTP.v1");
            if (string.IsNullOrWhiteSpace(user.MfaSecretProtected) || !MfaControllerCodeVerifier.TryVerify(protector.Unprotect(user.MfaSecretProtected), request.MfaCode, out var usedStep) || usedStep <= (user.MfaLastUsedStep ?? -1))
                return Unauthorized(new { mfaRequired = true, message = "Authenticator code is invalid or already used." });
            user.MfaLastUsedStep = usedStep;
            await db.SaveChangesAsync();
        }
        return Ok(await IssueTokens(user));
    }

    [HttpPost("refresh")]
    public async Task<ActionResult<AuthResponse>> Refresh(RefreshRequest request)
    {
        var hash = Hash(request.RefreshToken);
        var stored = await db.RefreshTokens.IgnoreQueryFilters().Include(x => x.User).SingleOrDefaultAsync(x => x.TokenHash == hash);
        if (stored?.User is null || stored.RevokedAtUtc is not null || stored.ExpiresAtUtc <= DateTime.UtcNow || !stored.User.IsActive)
            return Unauthorized(new { message = "Refresh token is invalid or expired." });
        tenantContext.SetTenantId(stored.User.TenantId);
        if (!await db.Tenants.AnyAsync(x => x.Id == stored.User.TenantId && x.Status == "Active"))
            return Unauthorized(new { message = "This school workspace is inactive." });
        stored.RevokedAtUtc = DateTime.UtcNow;
        return Ok(await IssueTokens(stored.User));
    }

    [HttpPost("logout"), Microsoft.AspNetCore.Authorization.Authorize]
    public async Task<IActionResult> Logout(RefreshRequest request)
    {
        var stored = await db.RefreshTokens.SingleOrDefaultAsync(x => x.TokenHash == Hash(request.RefreshToken));
        if (stored is not null) { stored.RevokedAtUtc = DateTime.UtcNow; await db.SaveChangesAsync(); }
        return NoContent();
    }

    [Authorize]
    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest request)
    {
        if (request.NewPassword.Length < 12)
            return BadRequest(new { message = "گذرواژه جدید باید حداقل ۱۲ نویسه داشته باشد." });
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(id, out var userId)) return Unauthorized();
        var user = await db.Users.FindAsync(userId);
        if (user is null || _hasher.VerifyHashedPassword(user, user.PasswordHash, request.CurrentPassword) == PasswordVerificationResult.Failed)
            return BadRequest(new { message = "گذرواژه فعلی صحیح نیست." });
        user.PasswordHash = _hasher.HashPassword(user, request.NewPassword);
        user.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return NoContent();
    }

    [Authorize(Roles = "Admin")]
    [HttpPost("users")]
    public async Task<IActionResult> CreateUser(CreateUserRequest request)
    {
        var allowedRoles = new[] { "Admin", "Staff", "Teacher", "Student", "Parent" };
        if (!allowedRoles.Contains(request.Role))
            return BadRequest(new { message = "نقش کاربری معتبر نیست." });
        if (request.Password.Length < 12)
            return BadRequest(new { message = "گذرواژه باید حداقل ۱۲ نویسه داشته باشد." });
        var email = request.Email.Trim().ToLowerInvariant();
        if (await db.Users.AnyAsync(x => x.Email == email))
            return Conflict(new { message = "این ایمیل قبلاً ثبت شده است." });
        var user = new SchoolUser { FullName=request.FullName.Trim(), Email=email, Role=request.Role, PreferredLanguage=request.PreferredLanguage == "en" ? "en" : "fa" };
        user.PasswordHash = _hasher.HashPassword(user, request.Password);
        db.Users.Add(user);
        await db.SaveChangesAsync();
        return Created($"/api/users/{user.Id}", new { user.Id, user.FullName, user.Email, user.Role, user.PreferredLanguage, user.IsActive });
    }

    private async Task<AuthResponse> IssueTokens(SchoolUser user)
    {
        var now = DateTime.UtcNow;
        var expires = now.AddMinutes(15);
        var claims = new[] { new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()), new Claim(ClaimTypes.Name, user.FullName), new Claim(ClaimTypes.Email, user.Email), new Claim(ClaimTypes.Role, user.Role), new Claim("tenant_id", user.TenantId.ToString()), new Claim("tenant_slug", (await db.Tenants.IgnoreQueryFilters().Where(x => x.Id == user.TenantId).Select(x => x.Slug).SingleAsync())), new Claim("preferred_language", user.PreferredLanguage) };
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(config["Jwt:Key"]!));
        var token = new JwtSecurityToken(config["Jwt:Issuer"], config["Jwt:Audience"], claims, now, expires, new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
        var refresh = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
        db.RefreshTokens.Add(new RefreshToken { UserId = user.Id, TokenHash = Hash(refresh), ExpiresAtUtc = now.AddDays(14) });
        await db.SaveChangesAsync();
        return new AuthResponse(new JwtSecurityTokenHandler().WriteToken(token), refresh, expires, user.FullName, user.Role);
    }
    private static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
}
