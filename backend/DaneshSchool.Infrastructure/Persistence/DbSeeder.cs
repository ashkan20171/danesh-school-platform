using DaneshSchool.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.EntityFrameworkCore;

namespace DaneshSchool.Infrastructure.Persistence;

public static class DbSeeder
{
    public static async Task SeedAsync(SchoolDbContext db, IConfiguration configuration)
    {
        await db.Database.EnsureCreatedAsync();
        if (!await db.Tenants.IgnoreQueryFilters().AnyAsync(x => x.Id == 1))
        {
            db.Tenants.Add(new Tenant { Id = 1, Name = "مدرسه دانش", Slug = "danesh-school", Status = "Active", DefaultLanguage = "fa", TimeZone = "Europe/Berlin", Currency = "EUR" });
            await db.SaveChangesAsync();
        }
        var planCatalog = new[]
        {
            new SubscriptionPlan { Code = "free", NameFa = "رایگان", NameEn = "Free", MonthlyPrice = 0, AnnualPrice = 0, MaxStudents = 100, MaxUsers = 5, MaxBranches = 1, FeaturesJson = "[\"core\",\"attendance\",\"grades\"]", SortOrder = 1 },
            new SubscriptionPlan { Code = "basic", NameFa = "پایه", NameEn = "Basic", MonthlyPrice = 19, AnnualPrice = 190, MaxStudents = 500, MaxUsers = 20, MaxBranches = 2, FeaturesJson = "[\"core\",\"attendance\",\"grades\",\"reports\"]", SortOrder = 2 },
            new SubscriptionPlan { Code = "professional", NameFa = "حرفه‌ای", NameEn = "Professional", MonthlyPrice = 49, AnnualPrice = 490, MaxStudents = 2000, MaxUsers = 100, MaxBranches = 10, FeaturesJson = "[\"core\",\"attendance\",\"grades\",\"reports\",\"hr\",\"transport\",\"ai\"]", SortOrder = 3 },
            new SubscriptionPlan { Code = "enterprise", NameFa = "سازمانی", NameEn = "Enterprise", MonthlyPrice = 149, AnnualPrice = 1490, MaxStudents = 100000, MaxUsers = 10000, MaxBranches = 1000, FeaturesJson = "[\"all\"]", SortOrder = 4 }
        };
        foreach (var plan in planCatalog)
            if (!await db.SubscriptionPlans.AnyAsync(x => x.Code == plan.Code)) db.SubscriptionPlans.Add(plan);
        await db.SaveChangesAsync();
        if (!await db.TenantSubscriptions.AnyAsync())
        {
            var freePlan = await db.SubscriptionPlans.SingleAsync(x => x.Code == "free");
            db.TenantSubscriptions.Add(new TenantSubscription { TenantId = 1, PlanId = freePlan.Id, Status = "Trial", BillingCycle = "Monthly", StartsAtUtc = DateTime.UtcNow, CurrentPeriodStartsAtUtc = DateTime.UtcNow, CurrentPeriodEndsAtUtc = DateTime.UtcNow.AddDays(14), TrialEndsAtUtc = DateTime.UtcNow.AddDays(14) });
            await db.SaveChangesAsync();
        }
        if (!await db.Branches.AnyAsync())
        {
            db.Branches.Add(new SchoolBranch { Name = "شعبه اصلی", Code = "MAIN", IsMain = true });
            await db.SaveChangesAsync();
        }
        if (!await db.Users.AnyAsync())
        {
            var email = configuration["SeedAdmin:Email"] ?? "admin@danesh.local";
            var password = configuration["SeedAdmin:Password"] ?? "ChangeMe!2026";
            var user = new SchoolUser { FullName = "مدیر سامانه", Email = email.ToLowerInvariant(), Role = "Admin", PreferredLanguage = "fa" };
            user.PasswordHash = new PasswordHasher<SchoolUser>().HashPassword(user, password);
            db.Users.Add(user);
        }
        var platformEmail = configuration["SeedPlatformAdmin:Email"];
        var platformPassword = configuration["SeedPlatformAdmin:Password"];
        var normalizedPlatformEmail = platformEmail?.Trim().ToLowerInvariant();
        var platformEmailTracked = db.ChangeTracker.Entries<SchoolUser>().Any(x => x.Entity.Email == normalizedPlatformEmail);
        if (!string.IsNullOrWhiteSpace(normalizedPlatformEmail) && !string.IsNullOrWhiteSpace(platformPassword) && platformPassword.Length >= 12 && !platformEmailTracked &&
            !await db.Users.IgnoreQueryFilters().AnyAsync(x => x.Email == normalizedPlatformEmail))
        {
            var platformAdmin = new SchoolUser { TenantId = 1, FullName = "Platform Administrator", Email = normalizedPlatformEmail!, Role = "PlatformAdmin", PreferredLanguage = "en" };
            platformAdmin.PasswordHash = new PasswordHasher<SchoolUser>().HashPassword(platformAdmin, platformPassword);
            db.Users.Add(platformAdmin);
        }
        var permissionCatalog = new (string Code, string Module, string Action, string Fa, string En)[]
        {
            ("dashboard.view","dashboard","view","مشاهده داشبورد","View dashboard"),
            ("students.view","students","view","مشاهده دانش‌آموزان","View students"), ("students.create","students","create","ایجاد دانش‌آموز","Create students"), ("students.update","students","update","ویرایش دانش‌آموز","Update students"), ("students.delete","students","delete","حذف دانش‌آموز","Delete students"),
            ("teachers.view","teachers","view","مشاهده معلمان","View teachers"), ("teachers.manage","teachers","manage","مدیریت معلمان","Manage teachers"),
            ("classes.view","classes","view","مشاهده کلاس‌ها","View classes"), ("classes.manage","classes","manage","مدیریت کلاس‌ها","Manage classes"),
            ("attendance.view","attendance","view","مشاهده حضور و غیاب","View attendance"), ("attendance.manage","attendance","manage","ثبت حضور و غیاب","Manage attendance"),
            ("grades.view","grades","view","مشاهده نمرات","View grades"), ("grades.manage","grades","manage","ثبت و ویرایش نمرات","Manage grades"),
            ("exams.view","exams","view","مشاهده آزمون‌ها","View exams"), ("exams.manage","exams","manage","مدیریت آزمون‌ها","Manage exams"),
            ("finance.view","finance","view","مشاهده امور مالی","View finance"), ("finance.manage","finance","manage","مدیریت امور مالی","Manage finance"),
            ("reports.view","reports","view","مشاهده گزارش‌ها","View reports"), ("reports.export","reports","export","خروجی گزارش‌ها","Export reports"),
            ("hr.view","hr","view","مشاهده منابع انسانی","View HR"), ("hr.manage","hr","manage","مدیریت منابع انسانی","Manage HR"),
            ("communications.view","communications","view","مشاهده ارتباطات","View communications"), ("communications.manage","communications","manage","مدیریت ارتباطات","Manage communications"),
            ("resources.view","resources","view","مشاهده منابع","View resources"), ("resources.manage","resources","manage","مدیریت منابع","Manage resources"),
            ("users.view","users","view","مشاهده کاربران","View users"), ("users.create","users","create","ایجاد کاربران","Create users"), ("users.manage","users","manage","مدیریت کاربران","Manage users"),
            ("roles.view","roles","view","مشاهده نقش‌ها","View roles"), ("roles.manage","roles","manage","مدیریت نقش‌ها و مجوزها","Manage roles and permissions"),
            ("audit.view","audit","view","مشاهده رویدادهای امنیتی","View audit events"), ("settings.manage","settings","manage","مدیریت تنظیمات مدرسه","Manage school settings"),
            ("analytics.view","analytics","view","مشاهده تحلیل‌ها","View analytics"), ("calendar.view","calendar","view","مشاهده تقویم","View calendar"), ("calendar.manage","calendar","manage","مدیریت تقویم","Manage calendar"),
            ("transport.view","transport","view","مشاهده سرویس مدارس","View transport"), ("transport.manage","transport","manage","مدیریت سرویس مدارس","Manage transport"),
            ("ai.use","ai","use","استفاده از دستیار هوشمند","Use AI assistant"),
            ("learning.manage","learning","manage","مدیریت محتوای یادگیری","Manage learning content"), ("learning.review","learning","review","بازبینی تمرین‌های یادگیری","Review learning submissions")
        };
        var existingCodes = await db.AccessPermissions.Select(x => x.Code).ToListAsync();
        foreach (var item in permissionCatalog.Where(x => !existingCodes.Contains(x.Code)))
            db.AccessPermissions.Add(new AccessPermission { Code = item.Code, Module = item.Module, Action = item.Action, NameFa = item.Fa, NameEn = item.En });
        var builtInRoles = new (string Name, string Code, string Description)[]
        {
            ("مدیر مدرسه", "school-admin", "نقش سیستمی مدیر مدرسه"),
            ("کارمند مدرسه", "school-staff", "دسترسی پایه کارکنان؛ قابل توسعه با مجوزهای اختصاصی"),
            ("معلم", "school-teacher", "دسترسی پایه معلمان؛ قابل توسعه با مجوزهای اختصاصی")
        };
        foreach (var item in builtInRoles)
            if (!await db.AccessRoles.AnyAsync(x => x.Code == item.Code))
                db.AccessRoles.Add(new AccessRole { Name = item.Name, Code = item.Code, Description = item.Description, IsSystem = true });
        await db.SaveChangesAsync();
        var allPermissionIds = await db.AccessPermissions.Select(x => x.Id).ToListAsync();
        var adminRole = await db.AccessRoles.SingleAsync(x => x.Code == "school-admin");
        var staffRole = await db.AccessRoles.SingleAsync(x => x.Code == "school-staff");
        var teacherRole = await db.AccessRoles.SingleAsync(x => x.Code == "school-teacher");
        var staffCodes = new[] { "dashboard.view", "analytics.view", "exams.view", "exams.manage", "finance.view", "finance.manage", "reports.view", "hr.view", "hr.manage", "resources.view", "resources.manage", "transport.view", "transport.manage", "calendar.view", "calendar.manage", "communications.view", "communications.manage", "learning.manage", "learning.review" };
        var teacherCodes = new[] { "dashboard.view", "exams.view", "reports.view", "calendar.view", "communications.view", "learning.manage", "learning.review" };
        var roleGrants = new[]
        {
            (Role: adminRole, PermissionIds: allPermissionIds),
            (Role: staffRole, PermissionIds: await db.AccessPermissions.Where(x => staffCodes.Contains(x.Code)).Select(x => x.Id).ToListAsync()),
            (Role: teacherRole, PermissionIds: await db.AccessPermissions.Where(x => teacherCodes.Contains(x.Code)).Select(x => x.Id).ToListAsync())
        };
        foreach (var grant in roleGrants)
        {
            var existingIds = await db.AccessRolePermissions.Where(x => x.RoleId == grant.Role.Id).Select(x => x.PermissionId).ToListAsync();
            foreach (var permissionId in grant.PermissionIds.Where(x => !existingIds.Contains(x)))
                db.AccessRolePermissions.Add(new AccessRolePermission { RoleId = grant.Role.Id, PermissionId = permissionId });
        }
        var staffUsers = await db.Users.Where(x => x.Role == "Staff").Select(x => x.Id).ToListAsync();
        var teacherUsers = await db.Users.Where(x => x.Role == "Teacher").Select(x => x.Id).ToListAsync();
        foreach (var userId in staffUsers)
            if (!await db.UserRoleAssignments.AnyAsync(x => x.UserId == userId && x.RoleId == staffRole.Id && x.BranchId == null))
                db.UserRoleAssignments.Add(new UserRoleAssignment { UserId = userId, RoleId = staffRole.Id });
        foreach (var userId in teacherUsers)
            if (!await db.UserRoleAssignments.AnyAsync(x => x.UserId == userId && x.RoleId == teacherRole.Id && x.BranchId == null))
                db.UserRoleAssignments.Add(new UserRoleAssignment { UserId = userId, RoleId = teacherRole.Id });

        if (!await db.Courses.AnyAsync())
        {
            db.Courses.AddRange(
                new Course { TitleFa="دوره ابتدایی", TitleEn="Primary School", DescriptionFa="برنامه آموزشی دوره ابتدایی", DescriptionEn="Primary education program", GradeRange="1-6", IsPublished=true },
                new Course { TitleFa="متوسطه اول", TitleEn="Middle School", DescriptionFa="برنامه آموزشی متوسطه اول", DescriptionEn="Middle school program", GradeRange="7-9", IsPublished=true },
                new Course { TitleFa="متوسطه دوم", TitleEn="High School", DescriptionFa="برنامه آموزشی متوسطه دوم", DescriptionEn="High school program", GradeRange="10-12", IsPublished=true });
        }
        await db.SaveChangesAsync();
    }
}
