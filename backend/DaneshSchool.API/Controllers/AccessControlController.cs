using DaneshSchool.Domain.Entities;
using DaneshSchool.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DaneshSchool.API.Controllers;

[ApiController, Route("api/access-control"), Authorize(Roles = "Admin")]
public sealed class AccessControlController(SchoolDbContext db) : ControllerBase
{
    [HttpGet("permissions")]
    public async Task<IActionResult> Permissions() => Ok(await db.AccessPermissions.AsNoTracking().OrderBy(x => x.Module).ThenBy(x => x.Action).ToListAsync());

    [HttpGet("roles")]
    public async Task<IActionResult> Roles()
    {
        var roles = await db.AccessRoles.AsNoTracking().OrderBy(x => x.Name).ToListAsync();
        var roleIds = roles.Select(x => x.Id).ToArray();
        var grants = await db.AccessRolePermissions.AsNoTracking().Where(x => roleIds.Contains(x.RoleId)).Select(x => new { x.RoleId, x.PermissionId }).ToListAsync();
        return Ok(roles.Select(x => new { x.Id, x.Name, x.Code, x.Description, x.IsSystem, x.IsActive, PermissionIds = grants.Where(g => g.RoleId == x.Id).Select(g => g.PermissionId).ToArray() }));
    }

    [HttpPost("roles")]
    public async Task<IActionResult> CreateRole(RoleRequest request)
    {
        var code = (request.Code ?? "").Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length > 120 || code.Length is < 3 or > 60 || code.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '-')) return BadRequest(new { message = "نام و کد نقش معتبر الزامی است." });
        if (await db.AccessRoles.AnyAsync(x => x.Code == code)) return Conflict(new { message = "کد نقش تکراری است." });
        var role = new AccessRole { Name = request.Name.Trim(), Code = code, Description = request.Description?.Trim() };
        db.AccessRoles.Add(role); await db.SaveChangesAsync();
        return Created($"/api/access-control/roles/{role.Id}", new { role.Id, role.Name, role.Code, role.Description, role.IsSystem, role.IsActive, PermissionIds = Array.Empty<int>() });
    }

    [HttpPut("roles/{id:int}")]
    public async Task<IActionResult> UpdateRole(int id, RoleRequest request)
    {
        var role = await db.AccessRoles.SingleOrDefaultAsync(x => x.Id == id); if (role is null) return NotFound();
        if (role.IsSystem) return BadRequest(new { message = "نقش سیستمی قابل تغییر نام یا حذف نیست." });
        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length > 120) return BadRequest(new { message = "نام نقش معتبر نیست." });
        role.Name = request.Name.Trim(); role.Description = request.Description?.Trim(); role.IsActive = request.IsActive; await db.SaveChangesAsync(); return NoContent();
    }

    [HttpPut("roles/{id:int}/permissions")]
    public async Task<IActionResult> SetPermissions(int id, PermissionSetRequest request)
    {
        var role = await db.AccessRoles.SingleOrDefaultAsync(x => x.Id == id); if (role is null) return NotFound();
        if (role.IsSystem) return BadRequest(new { message = "مجوزهای نقش سیستمی قابل تغییر نیستند." });
        var ids = (request.PermissionIds ?? []).Distinct().ToArray();
        if (ids.Length > 300 || await db.AccessPermissions.CountAsync(x => ids.Contains(x.Id)) != ids.Length) return BadRequest(new { message = "فهرست مجوزها نامعتبر است." });
        var current = await db.AccessRolePermissions.Where(x => x.RoleId == id).ToListAsync();
        db.AccessRolePermissions.RemoveRange(current.Where(x => !ids.Contains(x.PermissionId)));
        var currentIds = current.Select(x => x.PermissionId).ToHashSet();
        foreach (var permissionId in ids.Where(x => !currentIds.Contains(x))) db.AccessRolePermissions.Add(new AccessRolePermission { RoleId = id, PermissionId = permissionId });
        await db.SaveChangesAsync(); return Ok(new { roleId = id, permissionCount = ids.Length });
    }

    [HttpGet("users/{userId:int}/assignments")]
    public async Task<IActionResult> UserAssignments(int userId)
    {
        if (!await db.Users.AnyAsync(x => x.Id == userId)) return NotFound();
        return Ok(await db.UserRoleAssignments.Where(x => x.UserId == userId).Select(x => new { x.Id, x.RoleId, roleName = x.Role!.Name, x.BranchId, x.ExpiresAtUtc }).ToListAsync());
    }

    [HttpPost("users/{userId:int}/assignments")]
    public async Task<IActionResult> AssignRole(int userId, AssignRoleRequest request)
    {
        if (!await db.Users.AnyAsync(x => x.Id == userId)) return NotFound(new { message = "کاربر پیدا نشد." });
        if (!await db.AccessRoles.AnyAsync(x => x.Id == request.RoleId && x.IsActive)) return BadRequest(new { message = "نقش فعال معتبر نیست." });
        if (request.BranchId.HasValue && !await db.Branches.AnyAsync(x => x.Id == request.BranchId.Value && x.IsActive)) return BadRequest(new { message = "شعبه معتبر نیست." });
        if (request.ExpiresAtUtc.HasValue && request.ExpiresAtUtc <= DateTime.UtcNow) return BadRequest(new { message = "تاریخ انقضا باید در آینده باشد." });
        var existing = await db.UserRoleAssignments.AnyAsync(x => x.UserId == userId && x.RoleId == request.RoleId && x.BranchId == request.BranchId);
        if (existing) return Conflict(new { message = "این نقش قبلاً به کاربر تخصیص یافته است." });
        var assignment = new UserRoleAssignment { UserId = userId, RoleId = request.RoleId, BranchId = request.BranchId, ExpiresAtUtc = request.ExpiresAtUtc }; db.UserRoleAssignments.Add(assignment); await db.SaveChangesAsync();
        return Created($"/api/access-control/users/{userId}/assignments/{assignment.Id}", new { assignment.Id, assignment.UserId, assignment.RoleId, assignment.BranchId, assignment.ExpiresAtUtc });
    }

    [HttpDelete("assignments/{id:int}")]
    public async Task<IActionResult> RevokeAssignment(int id)
    {
        var assignment = await db.UserRoleAssignments.SingleOrDefaultAsync(x => x.Id == id); if (assignment is null) return NotFound(); db.UserRoleAssignments.Remove(assignment); await db.SaveChangesAsync(); return NoContent();
    }
}

public sealed record RoleRequest(string Name, string Code, string? Description, bool IsActive = true);
public sealed record PermissionSetRequest(int[] PermissionIds);
public sealed record AssignRoleRequest(int RoleId, int? BranchId = null, DateTime? ExpiresAtUtc = null);
