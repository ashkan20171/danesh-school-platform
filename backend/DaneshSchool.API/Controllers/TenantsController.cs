using System.Security.Claims;
using DaneshSchool.Domain.Entities;
using DaneshSchool.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DaneshSchool.API.Controllers;

[ApiController]
[Route("api/tenant")]
[Authorize]
public sealed class TenantsController(SchoolDbContext db, ITenantContext tenantContext) : ControllerBase
{
    [HttpGet("current")]
    public async Task<IActionResult> Current()
    {
        var tenant = await db.Tenants.AsNoTracking().SingleOrDefaultAsync(x => x.Id == tenantContext.TenantId);
        if (tenant is null) return NotFound();
        return Ok(new { tenant.Id, tenant.Name, tenant.Slug, tenant.Status, tenant.DefaultLanguage, tenant.TimeZone, tenant.Currency,
            branches = await db.Branches.AsNoTracking().Where(x => x.IsActive).OrderByDescending(x => x.IsMain).ThenBy(x => x.Name).ToListAsync(),
            currentAcademicYear = await db.AcademicYears.AsNoTracking().Where(x => x.IsCurrent).Select(x => new { x.Id, x.Name, x.StartsOn, x.EndsOn }).SingleOrDefaultAsync() });
    }

    [HttpPut("settings")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UpdateSettings(TenantSettingsRequest request)
    {
        var tenant = await db.Tenants.SingleOrDefaultAsync(x => x.Id == tenantContext.TenantId);
        if (tenant is null) return NotFound();
        if (string.IsNullOrWhiteSpace(request.Currency) || request.Currency.Length != 3 || request.Currency.Any(c => !char.IsAsciiLetter(c))) return BadRequest(new { message = "Currency must be a three-letter ISO code." });
        if (string.IsNullOrWhiteSpace(request.TimeZone)) return BadRequest(new { message = "Time zone is required." });
        try { _ = TimeZoneInfo.FindSystemTimeZoneById(request.TimeZone); }
        catch (TimeZoneNotFoundException) { return BadRequest(new { message = "Time zone identifier is not recognized." }); }
        catch (InvalidTimeZoneException) { return BadRequest(new { message = "Time zone identifier is invalid." }); }
        tenant.DefaultLanguage = request.DefaultLanguage == "en" ? "en" : "fa";
        tenant.TimeZone = request.TimeZone.Trim();
        tenant.Currency = request.Currency.Trim().ToUpperInvariant();
        await db.SaveChangesAsync();
        return Ok(new { tenant.Id, tenant.Name, tenant.Slug, tenant.DefaultLanguage, tenant.TimeZone, tenant.Currency });
    }

    [HttpGet("branches")]
    [Authorize(Roles = "Admin,Staff")]
    public async Task<IActionResult> Branches() => Ok(await db.Branches.AsNoTracking().OrderByDescending(x => x.IsMain).ThenBy(x => x.Name).ToListAsync());

    [HttpPost("branches")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> CreateBranch(BranchRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length > 200 || string.IsNullOrWhiteSpace(request.Code) || request.Code.Trim().Length > 40) return BadRequest(new { message = "نام (حداکثر ۲۰۰ نویسه) و کد شعبه (حداکثر ۴۰ نویسه) الزامی است." });
        var code = request.Code.Trim().ToUpperInvariant();
        if (await db.Branches.AnyAsync(x => x.Code == code)) return Conflict(new { message = "کد شعبه تکراری است." });
        var item = new SchoolBranch { Name = request.Name.Trim(), Code = code, Address = request.Address?.Trim(), Phone = request.Phone?.Trim(), IsMain = request.IsMain };
        if (item.IsMain) foreach (var old in await db.Branches.Where(x => x.IsMain).ToListAsync()) old.IsMain = false;
        db.Branches.Add(item); await db.SaveChangesAsync(); return Created($"/api/tenant/branches/{item.Id}", item);
    }

    [HttpPatch("branches/{id:int}/status")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UpdateBranchStatus(int id, [FromBody] bool isActive)
    {
        var branch = await db.Branches.SingleOrDefaultAsync(x => x.Id == id);
        if (branch is null) return NotFound();
        if (branch.IsMain && !isActive && await db.Branches.CountAsync(x => x.IsActive) <= 1)
            return BadRequest(new { message = "At least one active campus must remain." });
        branch.IsActive = isActive;
        await db.SaveChangesAsync();
        return Ok(new { branch.Id, branch.IsActive });
    }

    [HttpGet("academic-years")]
    [Authorize(Roles = "Admin,Staff,Teacher")]
    public async Task<IActionResult> AcademicYears() => Ok(await db.AcademicYears.AsNoTracking().OrderByDescending(x => x.StartsOn).ToListAsync());

    [HttpPost("academic-years")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> CreateAcademicYear(AcademicYearRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length > 50 || request.EndsOn <= request.StartsOn) return BadRequest(new { message = "نام (حداکثر ۵۰ نویسه) و بازه زمانی معتبر الزامی است." });
        if (await db.AcademicYears.AnyAsync(x => x.Name == request.Name.Trim())) return Conflict(new { message = "این سال تحصیلی قبلاً ثبت شده است." });
        if (request.IsCurrent) foreach (var old in await db.AcademicYears.Where(x => x.IsCurrent).ToListAsync()) old.IsCurrent = false;
        var item = new AcademicYear { Name = request.Name.Trim(), StartsOn = request.StartsOn, EndsOn = request.EndsOn, IsCurrent = request.IsCurrent };
        db.AcademicYears.Add(item); await db.SaveChangesAsync(); return Created($"/api/tenant/academic-years/{item.Id}", item);
    }

    [HttpGet("academic-years/{id:int}/terms")]
    [Authorize(Roles = "Admin,Staff,Teacher")]
    public async Task<IActionResult> Terms(int id)
    {
        if (!await db.AcademicYears.AnyAsync(x => x.Id == id)) return NotFound();
        return Ok(await db.AcademicTerms.AsNoTracking().Where(x => x.AcademicYearId == id).OrderBy(x => x.StartsOn).ToListAsync());
    }

    [HttpPost("academic-years/{id:int}/terms")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> CreateTerm(int id, AcademicTermRequest request)
    {
        var year = await db.AcademicYears.SingleOrDefaultAsync(x => x.Id == id);
        if (year is null) return NotFound();
        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length > 80 || request.EndsOn <= request.StartsOn || request.StartsOn < year.StartsOn || request.EndsOn > year.EndsOn)
            return BadRequest(new { message = "بازه ترم باید داخل بازه سال تحصیلی باشد." });
        var term = new AcademicTerm { AcademicYearId = id, Name = request.Name.Trim(), StartsOn = request.StartsOn, EndsOn = request.EndsOn };
        db.AcademicTerms.Add(term); await db.SaveChangesAsync(); return Created($"/api/tenant/academic-years/{id}/terms/{term.Id}", term);
    }

    [HttpGet("organization-units")]
    [Authorize(Roles = "Admin,Staff")]
    public async Task<IActionResult> OrganizationUnits() => Ok(await db.OrganizationUnits.AsNoTracking().OrderBy(x => x.Name).ToListAsync());

    [HttpPost("organization-units")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> CreateOrganizationUnit(OrganizationUnitRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length > 160 || string.IsNullOrWhiteSpace(request.Code) || request.Code.Trim().Length > 40 || string.IsNullOrWhiteSpace(request.UnitType) || request.UnitType.Trim().Length > 40) return BadRequest(new { message = "نام، کد و نوع واحد باید در محدوده مجاز باشند." });
        var code = request.Code.Trim().ToUpperInvariant();
        if (await db.OrganizationUnits.AnyAsync(x => x.Code == code)) return Conflict(new { message = "کد واحد تکراری است." });
        if (request.ParentUnitId.HasValue && !await db.OrganizationUnits.AnyAsync(x => x.Id == request.ParentUnitId.Value)) return BadRequest(new { message = "واحد والد معتبر نیست." });
        var item = new OrganizationUnit { Name = request.Name.Trim(), Code = code, UnitType = request.UnitType.Trim(), ParentUnitId = request.ParentUnitId };
        db.OrganizationUnits.Add(item); await db.SaveChangesAsync(); return Created($"/api/tenant/organization-units/{item.Id}", item);
    }
}

[ApiController]
[Route("api/platform/tenants")]
[Authorize(Roles = "PlatformAdmin")]
public sealed class PlatformTenantsController(SchoolDbContext db, ITenantContext tenantContext) : ControllerBase
{
    private readonly Microsoft.AspNetCore.Identity.PasswordHasher<SchoolUser> passwordHasher = new();

    [HttpGet]
    public async Task<IActionResult> List() => Ok(await db.Tenants.AsNoTracking().OrderBy(x => x.Name).ToListAsync());

    [HttpPatch("{id:int}/status")]
    public async Task<IActionResult> UpdateStatus(int id, [FromBody] string status)
    {
        if (status is not ("Active" or "Suspended")) return BadRequest(new { message = "Status must be Active or Suspended." });
        var tenant = await db.Tenants.SingleOrDefaultAsync(x => x.Id == id);
        if (tenant is null) return NotFound();
        tenant.Status = status;
        await db.SaveChangesAsync();
        return Ok(new { tenant.Id, tenant.Status });
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateTenantRequest request)
    {
        var slug = (request.Slug ?? "").Trim().ToLowerInvariant();
        var currency = string.IsNullOrWhiteSpace(request.Currency) ? "EUR" : request.Currency.Trim().ToUpperInvariant();
        var timeZone = string.IsNullOrWhiteSpace(request.TimeZone) ? "Europe/Berlin" : request.TimeZone.Trim();
        var validTimeZone = true;
        try { _ = TimeZoneInfo.FindSystemTimeZoneById(timeZone); } catch (TimeZoneNotFoundException) { validTimeZone = false; } catch (InvalidTimeZoneException) { validTimeZone = false; }
        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length > 200 || slug.Length < 3 || slug.Length > 80 || slug.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '-') ||
            string.IsNullOrWhiteSpace(request.AdminFullName) || string.IsNullOrWhiteSpace(request.AdminEmail) || request.AdminEmail.Trim().Length > 256 ||
            !System.Net.Mail.MailAddress.TryCreate(request.AdminEmail.Trim(), out _) || string.IsNullOrWhiteSpace(request.AdminPassword) || request.AdminPassword.Length < 12 ||
            currency.Length != 3 || currency.Any(c => !char.IsAsciiLetter(c)) || !validTimeZone)
            return BadRequest(new { message = "مشخصات مدرسه، منطقه زمانی، واحد پول و حساب مدیر باید معتبر باشند؛ گذرواژه مدیر حداقل ۱۲ نویسه باشد." });
        if (await db.Tenants.AnyAsync(x => x.Slug == slug)) return Conflict(new { message = "این شناسه قبلاً استفاده شده است." });
        await using var transaction = await db.Database.BeginTransactionAsync();
        var tenant = new Tenant { Name = request.Name.Trim(), Slug = slug, DefaultLanguage = request.DefaultLanguage == "en" ? "en" : "fa", TimeZone = timeZone, Currency = currency };
        db.Tenants.Add(tenant); await db.SaveChangesAsync();
        tenantContext.SetTenantId(tenant.Id);
        db.Branches.Add(new SchoolBranch { Name = request.Name.Trim(), Code = "MAIN", IsMain = true });
        var admin = new SchoolUser { FullName = request.AdminFullName.Trim(), Email = request.AdminEmail.Trim().ToLowerInvariant(), Role = "Admin", PreferredLanguage = tenant.DefaultLanguage };
        admin.PasswordHash = passwordHasher.HashPassword(admin, request.AdminPassword);
        db.Users.Add(admin);
        var freePlan = await db.SubscriptionPlans.SingleOrDefaultAsync(x => x.Code == "free" && x.IsActive);
        if (freePlan is not null)
        {
            var trialStart = DateTime.UtcNow;
            db.TenantSubscriptions.Add(new TenantSubscription { PlanId = freePlan.Id, Status = "Trial", BillingCycle = "Monthly", StartsAtUtc = trialStart, CurrentPeriodStartsAtUtc = trialStart, CurrentPeriodEndsAtUtc = trialStart.AddDays(14), TrialEndsAtUtc = trialStart.AddDays(14) });
        }
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return Created($"/api/platform/tenants/{tenant.Id}", new { tenant.Id, tenant.Name, tenant.Slug, adminEmail = admin.Email });
    }
}

public sealed record TenantSettingsRequest(string DefaultLanguage, string TimeZone, string Currency);
public sealed record BranchRequest(string Name, string Code, string? Address, string? Phone, bool IsMain = false);
public sealed record AcademicYearRequest(string Name, DateOnly StartsOn, DateOnly EndsOn, bool IsCurrent = false);
public sealed record AcademicTermRequest(string Name, DateOnly StartsOn, DateOnly EndsOn);
public sealed record OrganizationUnitRequest(string Name, string Code, string UnitType = "Department", int? ParentUnitId = null);
public sealed record CreateTenantRequest(string Name, string Slug, string AdminFullName, string AdminEmail, string AdminPassword, string DefaultLanguage = "fa", string TimeZone = "Europe/Berlin", string Currency = "EUR");
