using System.Security.Claims;
using DaneshSchool.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;

namespace DaneshSchool.API.Security;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public sealed class PermissionAuthorizeAttribute(string permissionCode) : Attribute, IAsyncAuthorizationFilter
{
    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var user = context.HttpContext.User;
        if (user.Identity?.IsAuthenticated != true) { context.Result = new UnauthorizedResult(); return; }
        if (user.IsInRole("PlatformAdmin") || user.IsInRole("Admin")) return;
        var tenantClaim = user.FindFirstValue("tenant_id");
        var userClaim = user.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(tenantClaim, out var tenantId) || !int.TryParse(userClaim, out var userId)) { context.Result = new ForbidResult(); return; }
        var db = context.HttpContext.RequestServices.GetRequiredService<SchoolDbContext>();
        var branchValue = context.RouteData.Values.TryGetValue("branchId", out var routeBranch) ? routeBranch?.ToString() : context.HttpContext.Request.Query["branchId"].FirstOrDefault();
        int? branchId = int.TryParse(branchValue, out var parsedBranch) ? parsedBranch : null;
        var allowed = await (from assignment in db.UserRoleAssignments
            join role in db.AccessRoles on assignment.RoleId equals role.Id
            join rp in db.AccessRolePermissions on role.Id equals rp.RoleId
            join permission in db.AccessPermissions on rp.PermissionId equals permission.Id
            where assignment.UserId == userId && assignment.TenantId == tenantId && role.IsActive && permission.Code == permissionCode
                && (!assignment.ExpiresAtUtc.HasValue || assignment.ExpiresAtUtc > DateTime.UtcNow)
                && (!assignment.BranchId.HasValue || (branchId.HasValue && assignment.BranchId == branchId))
            select assignment.Id).AnyAsync();
        if (!allowed) context.Result = new ForbidResult();
    }
}
