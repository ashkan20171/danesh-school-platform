using System.Text;
using System.Security.Claims;
using System.Threading.RateLimiting;
using DaneshSchool.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);
var jwtKey = builder.Configuration["Jwt:Key"] ?? throw new InvalidOperationException("Jwt:Key is required.");
if (builder.Environment.IsProduction())
{
    if (jwtKey.Length < 48 || jwtKey.Contains("CHANGE_THIS", StringComparison.OrdinalIgnoreCase) || jwtKey.Contains("DEV_ONLY", StringComparison.OrdinalIgnoreCase) || jwtKey.Contains("REPLACE", StringComparison.OrdinalIgnoreCase) || jwtKey.Contains("PLACEHOLDER", StringComparison.OrdinalIgnoreCase))
        throw new InvalidOperationException("Production requires a unique JWT signing key of at least 48 characters.");
    var productionConnection = builder.Configuration.GetConnectionString("SchoolDb");
    if (string.IsNullOrWhiteSpace(productionConnection) || productionConnection.Contains("REPLACE", StringComparison.OrdinalIgnoreCase) || productionConnection.Contains("SET_MSSQL", StringComparison.OrdinalIgnoreCase))
        throw new InvalidOperationException("A real production SQL Server connection string and password are required.");
    var initialAdminPassword = Environment.GetEnvironmentVariable("SeedAdmin__Password");
    if (string.IsNullOrWhiteSpace(initialAdminPassword) || initialAdminPassword.Length < 12 || initialAdminPassword.Contains("REPLACE", StringComparison.OrdinalIgnoreCase) || initialAdminPassword.Contains("PLACEHOLDER", StringComparison.OrdinalIgnoreCase))
        throw new InvalidOperationException("Set a unique SeedAdmin__Password of at least 12 characters through a secret provider before production startup.");
    var origins = builder.Configuration.GetSection("AllowedOrigins").Get<string[]>() ?? [];
    if (origins.Length == 0 || origins.Any(x => x.Contains("localhost", StringComparison.OrdinalIgnoreCase) || x == "*"))
        throw new InvalidOperationException("Production AllowedOrigins must contain the exact public HTTPS origin(s).");
    if (string.IsNullOrWhiteSpace(builder.Configuration["DataProtection:KeyRingPath"]))
        throw new InvalidOperationException("Production requires a persistent DataProtection:KeyRingPath.");
    var stripeSecret = builder.Configuration["Stripe:SecretKey"] ?? Environment.GetEnvironmentVariable("STRIPE_SECRET_KEY");
    var stripeWebhookSecret = builder.Configuration["Stripe:WebhookSecret"] ?? Environment.GetEnvironmentVariable("STRIPE_WEBHOOK_SECRET");
    var stripeSuccessUrl = builder.Configuration["Stripe:SuccessUrl"] ?? Environment.GetEnvironmentVariable("STRIPE_SUCCESS_URL");
    var stripeCancelUrl = builder.Configuration["Stripe:CancelUrl"] ?? Environment.GetEnvironmentVariable("STRIPE_CANCEL_URL");
    if (string.IsNullOrWhiteSpace(stripeSecret) || string.IsNullOrWhiteSpace(stripeWebhookSecret) ||
        !Uri.TryCreate(stripeSuccessUrl, UriKind.Absolute, out var stripeSuccessUri) || stripeSuccessUri.Scheme != Uri.UriSchemeHttps ||
        !Uri.TryCreate(stripeCancelUrl, UriKind.Absolute, out var stripeCancelUri) || stripeCancelUri.Scheme != Uri.UriSchemeHttps)
        throw new InvalidOperationException("Production requires Stripe secret/webhook secrets and absolute HTTPS success/cancel URLs.");
    var platformAdminPassword = Environment.GetEnvironmentVariable("SeedPlatformAdmin__Password");
    if (string.IsNullOrWhiteSpace(builder.Configuration["SeedPlatformAdmin:Email"]) || string.IsNullOrWhiteSpace(platformAdminPassword) || platformAdminPassword.Length < 16 || platformAdminPassword.Contains("REPLACE", StringComparison.OrdinalIgnoreCase) || platformAdminPassword.Contains("PLACEHOLDER", StringComparison.OrdinalIgnoreCase))
        throw new InvalidOperationException("Production requires SeedPlatformAdmin:Email and a unique SeedPlatformAdmin__Password of at least 16 characters.");
}
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<DaneshSchool.Infrastructure.Persistence.ScopedTenantContext>();
builder.Services.AddScoped<DaneshSchool.Infrastructure.Persistence.ITenantContext>(sp =>
{
    var tenant = sp.GetRequiredService<DaneshSchool.Infrastructure.Persistence.ScopedTenantContext>();
    var claim = sp.GetRequiredService<IHttpContextAccessor>().HttpContext?.User.FindFirstValue("tenant_id");
    if (int.TryParse(claim, out var tenantId) && tenantId > 0) tenant.SetTenantId(tenantId);
    return tenant;
});
builder.Services.AddScoped<DaneshSchool.API.Services.AuditSaveChangesInterceptor>();
builder.Services.AddDbContext<SchoolDbContext>((sp, o) => o.UseSqlServer(builder.Configuration.GetConnectionString("SchoolDb"))
    .AddInterceptors(sp.GetRequiredService<DaneshSchool.API.Services.AuditSaveChangesInterceptor>()));
var keyRingPath = builder.Configuration["DataProtection:KeyRingPath"];
var dataProtection = builder.Services.AddDataProtection().SetApplicationName("DaneshSchool");
if (!string.IsNullOrWhiteSpace(keyRingPath))
{
    Directory.CreateDirectory(keyRingPath);
    dataProtection.PersistKeysToFileSystem(new DirectoryInfo(keyRingPath));
}
builder.Services.AddControllers();
builder.Services.AddHttpClient("SchoolAi", client => { client.Timeout = TimeSpan.FromSeconds(45); });
builder.Services.AddHttpClient("ExpoPush", client => { client.Timeout = TimeSpan.FromSeconds(15); });
builder.Services.AddHttpClient("Stripe", client => { client.BaseAddress = new Uri("https://api.stripe.com/"); client.Timeout = TimeSpan.FromSeconds(30); });
builder.Services.AddScoped<DaneshSchool.API.Services.StripeCheckoutService>();
builder.Services.AddScoped<DaneshSchool.API.Services.ExpoPushService>();
builder.Services.AddRateLimiter(options => {
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("auth-login", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 5, Window = TimeSpan.FromMinutes(5), QueueLimit = 0, AutoReplenishment = true }));
    options.AddPolicy("ai-chat", context => RateLimitPartition.GetFixedWindowLimiter(
        context.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? context.Connection.RemoteIpAddress?.ToString() ?? "anonymous",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1), QueueLimit = 0, AutoReplenishment = true }));
});
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<DaneshSchool.API.Security.ReportSessionStore>();
builder.Services.AddScoped<DaneshSchool.API.Services.ReportFactory>();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c => {
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "Danesh School API", Version = "v1", Description = "Bilingual school management API" });
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme { Name="Authorization", Type=SecuritySchemeType.Http, Scheme="bearer", BearerFormat="JWT", In=ParameterLocation.Header });
    c.AddSecurityRequirement(new OpenApiSecurityRequirement { { new OpenApiSecurityScheme { Reference = new OpenApiReference { Type=ReferenceType.SecurityScheme, Id="Bearer" } }, Array.Empty<string>() } });
});
builder.Services.AddCors(o => o.AddPolicy("Frontend", p => p.WithOrigins(builder.Configuration.GetSection("AllowedOrigins").Get<string[]>() ?? ["http://localhost:5173"]).AllowAnyHeader().AllowAnyMethod()));
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o => {
    o.TokenValidationParameters = new TokenValidationParameters {
        ValidateIssuer=true, ValidateAudience=true, ValidateLifetime=true, ValidateIssuerSigningKey=true,
        ValidIssuer=builder.Configuration["Jwt:Issuer"], ValidAudience=builder.Configuration["Jwt:Audience"],
        IssuerSigningKey=new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
        ClockSkew=TimeSpan.FromSeconds(30)
    };
});
builder.Services.AddAuthorization();
builder.Services.AddHealthChecks().AddDbContextCheck<SchoolDbContext>("sqlserver");

var stimulsoftLicense = builder.Configuration["STIMULSOFT_LICENSE_KEY"] ?? Environment.GetEnvironmentVariable("STIMULSOFT_LICENSE_KEY");
if (!string.IsNullOrWhiteSpace(stimulsoftLicense))
    Stimulsoft.Base.StiLicense.Key = stimulsoftLicense;

var app = builder.Build();
app.UseExceptionHandler(error => error.Run(async context => {
    context.Response.StatusCode = StatusCodes.Status500InternalServerError;
    context.Response.ContentType = "application/problem+json";
    await context.Response.WriteAsJsonAsync(new { title = "Unexpected server error", status = 500, traceId = context.TraceIdentifier });
}));
if (app.Environment.IsDevelopment()) app.UseHttpsRedirection();
if (!app.Environment.IsDevelopment()) app.UseHsts();
app.Use(async (context, next) =>
{
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    context.Response.Headers["X-Frame-Options"] = "DENY";
    context.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
    context.Response.Headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";
    await next();
});
app.UseRouting();
app.UseCors("Frontend");
app.UseAuthentication();
app.Use(async (context, next) =>
{
    if (context.User.Identity?.IsAuthenticated == true && !context.User.IsInRole("PlatformAdmin"))
    {
        var tenantClaim = context.User.FindFirstValue("tenant_id");
        if (!int.TryParse(tenantClaim, out var tenantId))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return;
        }
        var tenantDb = context.RequestServices.GetRequiredService<SchoolDbContext>();
        var active = await tenantDb.Tenants.AsNoTracking().AnyAsync(x => x.Id == tenantId && x.Status == "Active");
        if (!active)
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            await context.Response.WriteAsJsonAsync(new { message = "This school workspace is inactive." });
            return;
        }

        // Enforce subscription capacity at the API boundary for the core create operations.
        if (HttpMethods.IsPost(context.Request.Method))
        {
            var path = context.Request.Path.Value?.TrimEnd('/').ToLowerInvariant();
            var quotaKind = path switch
            {
                "/api/students" => "students",
                "/api/users" => "users",
                "/api/tenant/branches" => "branches",
                _ => null
            };
            if (quotaKind is not null)
            {
                var subscription = await tenantDb.TenantSubscriptions.AsNoTracking().Include(x => x.Plan)
                    .Where(x => x.Status == "Active" || x.Status == "Trial" || x.Status == "PastDue")
                    .OrderByDescending(x => x.CreatedAtUtc).FirstOrDefaultAsync();
                var now = DateTime.UtcNow;
                var valid = subscription is not null && subscription.Plan is not null &&
                    (subscription.Status == "Active" && subscription.CurrentPeriodEndsAtUtc > now ||
                     subscription.Status == "Trial" && subscription.TrialEndsAtUtc > now ||
                     subscription.Status == "PastDue" && subscription.GracePeriodEndsAtUtc > now);
                if (!valid)
                {
                    context.Response.StatusCode = StatusCodes.Status402PaymentRequired;
                    await context.Response.WriteAsJsonAsync(new { code = "subscription_required", message = "An active subscription or valid trial is required to create more records." });
                    return;
                }
                var current = quotaKind switch
                {
                    "students" => await tenantDb.Students.CountAsync(x => x.IsActive),
                    "users" => await tenantDb.Users.CountAsync(x => x.IsActive),
                    _ => await tenantDb.Branches.CountAsync(x => x.IsActive)
                };
                var limit = quotaKind switch
                {
                    "students" => subscription!.Plan!.MaxStudents,
                    "users" => subscription!.Plan!.MaxUsers,
                    _ => subscription!.Plan!.MaxBranches
                };
                if (current >= limit)
                {
                    context.Response.StatusCode = StatusCodes.Status409Conflict;
                    await context.Response.WriteAsJsonAsync(new { code = "plan_limit_reached", resource = quotaKind, current, limit, message = "The current subscription capacity has been reached. Upgrade the plan to continue." });
                    return;
                }
            }
        }
    }
    await next();
});
app.UseRateLimiter();
app.UseAuthorization();
if (app.Environment.IsDevelopment()) { app.UseSwagger(); app.UseSwaggerUI(); }
app.MapControllers();
app.MapHealthChecks("/health/live", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions { Predicate = _ => false });
app.MapHealthChecks("/health/ready");
app.MapHealthChecks("/health");
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<SchoolDbContext>();
    await DbSeeder.SeedAsync(db, app.Configuration);
}
app.Run();

