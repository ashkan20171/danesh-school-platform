using DaneshSchool.API.Security;
using System.Security.Claims;
using DaneshSchool.Domain.Entities;
using DaneshSchool.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DaneshSchool.API.Controllers;

[ApiController, Route("api/transport"), Authorize]
public sealed class TransportController(SchoolDbContext db) : ControllerBase
{
    private int UserId => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

    [HttpGet("overview"), Authorize(Roles = "Admin,Staff")]
    [PermissionAuthorize("transport.view")]
    public async Task<IActionResult> Overview()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        return Ok(new {
            vehicles = await db.TransportVehicles.AsNoTracking().CountAsync(x => x.IsActive),
            routes = await db.TransportRoutes.AsNoTracking().CountAsync(x => x.IsActive),
            assignedStudents = await db.StudentTransportAssignments.AsNoTracking().CountAsync(x => x.Status == "Active" && x.StartsOn <= today && (x.EndsOn == null || x.EndsOn >= today)),
            todayTrips = await db.TransportTrips.AsNoTracking().CountAsync(x => x.TripDate == today)
        });
    }

    [HttpGet("vehicles"), Authorize(Roles = "Admin,Staff")]
    [PermissionAuthorize("transport.view")]
    public async Task<IActionResult> Vehicles() => Ok(await db.TransportVehicles.AsNoTracking().OrderBy(x => x.PlateNumber)
        .Select(x => new { x.Id, x.PlateNumber, x.Model, x.Capacity, x.Notes, x.IsActive }).ToListAsync());

    [HttpPost("vehicles"), Authorize(Roles = "Admin,Staff")]
    [PermissionAuthorize("transport.manage")]
    public async Task<IActionResult> CreateVehicle(VehicleRequest dto)
    {
        if (string.IsNullOrWhiteSpace(dto.PlateNumber) || dto.PlateNumber.Length > 30 || string.IsNullOrWhiteSpace(dto.Model) || dto.Model.Length > 120 || dto.Capacity is < 1 or > 100 || dto.Notes?.Length > 500)
            return BadRequest(new { message = "اطلاعات خودرو معتبر نیست." });
        var plate = dto.PlateNumber.Trim().ToUpperInvariant();
        if (await db.TransportVehicles.AnyAsync(x => x.PlateNumber == plate)) return Conflict(new { message = "این پلاک قبلاً ثبت شده است." });
        var entity = new TransportVehicle { PlateNumber = plate, Model = dto.Model.Trim(), Capacity = dto.Capacity, Notes = dto.Notes?.Trim() };
        db.TransportVehicles.Add(entity); await db.SaveChangesAsync();
        return Ok(new { entity.Id, entity.PlateNumber, entity.Model, entity.Capacity, entity.IsActive });
    }

    [HttpGet("routes"), Authorize(Roles = "Admin,Staff")]
    [PermissionAuthorize("transport.view")]
    public async Task<IActionResult> Routes() => Ok(await db.TransportRoutes.AsNoTracking().Include(x => x.Vehicle).Include(x => x.Stops)
        .OrderBy(x => x.Name).Select(x => new { x.Id, x.Name, x.Direction, x.DriverName, x.DriverPhone, x.IsActive, vehicle = x.Vehicle!.PlateNumber, vehicleCapacity = x.Vehicle!.Capacity,
            stops = x.Stops.OrderBy(s => s.Sequence).Select(s => new { s.Id, s.Name, s.Sequence, s.PickupTime, s.Address }) }).ToListAsync());

    [HttpPost("routes"), Authorize(Roles = "Admin,Staff")]
    [PermissionAuthorize("transport.manage")]
    public async Task<IActionResult> CreateRoute(RouteRequest dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Name) || dto.Name.Length > 160 || string.IsNullOrWhiteSpace(dto.DriverName) || dto.DriverName.Length > 160 || dto.DriverPhone?.Length > 40 ||
            !new[] { "Pickup", "Dropoff", "Both" }.Contains(dto.Direction) || dto.Stops is null || dto.Stops.Count is < 1 or > 50 ||
            dto.Stops.Any(s => string.IsNullOrWhiteSpace(s.Name) || s.Name.Length > 160 || s.Sequence < 1 || string.IsNullOrWhiteSpace(s.PickupTime) || s.PickupTime.Length != 5 || !TimeOnly.TryParseExact(s.PickupTime, "HH:mm", out _) || s.Address?.Length > 300) || dto.Stops.Select(s => s.Sequence).Distinct().Count() != dto.Stops.Count || dto.Stops.Any(s => s.Sequence > 50))
            return BadRequest(new { message = "اطلاعات مسیر یا ایستگاه‌ها معتبر نیست." });
        var vehicle = await db.TransportVehicles.SingleOrDefaultAsync(x => x.Id == dto.VehicleId && x.IsActive);
        if (vehicle is null) return BadRequest(new { message = "خودروی فعال یافت نشد." });
        var route = new TransportRoute { Name = dto.Name.Trim(), Direction = dto.Direction, DriverName = dto.DriverName.Trim(), DriverPhone = dto.DriverPhone?.Trim() ?? "", VehicleId = vehicle.Id,
            Stops = dto.Stops.OrderBy(s => s.Sequence).Select(s => new TransportStop { Name = s.Name.Trim(), Sequence = s.Sequence, PickupTime = s.PickupTime, Address = s.Address?.Trim() }).ToList() };
        db.TransportRoutes.Add(route); await db.SaveChangesAsync();
        return Ok(new { route.Id, route.Name, stops = route.Stops.Count });
    }

    [HttpGet("students"), Authorize(Roles = "Admin,Staff")]
    [PermissionAuthorize("transport.view")]
    public async Task<IActionResult> Students() => Ok(await db.Students.AsNoTracking().Where(x => x.IsActive).OrderBy(x => x.LastName)
        .Select(x => new { x.Id, name = x.FirstName + " " + x.LastName, x.StudentNumber, x.GradeLevel }).ToListAsync());

    [HttpGet("assignments"), Authorize(Roles = "Admin,Staff")]
    [PermissionAuthorize("transport.view")]
    public async Task<IActionResult> Assignments() => Ok(await AssignmentQuery().OrderByDescending(x => x.CreatedAtUtc).Take(1000).ToListAsync());

    [HttpPost("assignments"), Authorize(Roles = "Admin,Staff")]
    [PermissionAuthorize("transport.manage")]
    public async Task<IActionResult> Assign(AssignmentRequest dto)
    {
        if (dto.StartsOn == default || dto.EndsOn.HasValue && dto.EndsOn.Value < dto.StartsOn || !new[] { "Pickup", "Dropoff", "Both" }.Contains(dto.Direction) || dto.Notes?.Length > 500)
            return BadRequest(new { message = "تاریخ یا جهت سرویس معتبر نیست." });
        var student = await db.Students.SingleOrDefaultAsync(x => x.Id == dto.StudentId && x.IsActive);
        var route = await db.TransportRoutes.Include(x => x.Stops).Include(x => x.Vehicle).SingleOrDefaultAsync(x => x.Id == dto.RouteId && x.IsActive);
        if (student is null || route is null) return BadRequest(new { message = "دانش‌آموز یا مسیر فعال یافت نشد." });
        if (!route.Stops.Any(x => x.Id == dto.StopId)) return BadRequest(new { message = "ایستگاه انتخاب‌شده متعلق به این مسیر نیست." });
        if (await db.StudentTransportAssignments.AnyAsync(x => x.StudentId == dto.StudentId && x.Status == "Active" && (!x.EndsOn.HasValue || x.EndsOn >= dto.StartsOn) && (!dto.EndsOn.HasValue || x.StartsOn <= dto.EndsOn)))
            return Conflict(new { message = "برای این بازه زمانی، سرویس فعال دیگری برای دانش‌آموز ثبت شده است." });
        var activeCount = await db.StudentTransportAssignments.CountAsync(x => x.RouteId == dto.RouteId && x.Status == "Active" && x.StartsOn <= (dto.EndsOn ?? DateOnly.MaxValue) && (!x.EndsOn.HasValue || x.EndsOn >= dto.StartsOn));
        if (activeCount >= route.Vehicle!.Capacity) return Conflict(new { message = "ظرفیت خودروی این مسیر تکمیل است." });
        var assignment = new StudentTransportAssignment { StudentId = dto.StudentId, RouteId = dto.RouteId, StopId = dto.StopId, Direction = dto.Direction, StartsOn = dto.StartsOn, EndsOn = dto.EndsOn, Notes = dto.Notes?.Trim() };
        db.StudentTransportAssignments.Add(assignment); await db.SaveChangesAsync();
        return Ok(new { assignment.Id, assignment.StudentId, assignment.RouteId, assignment.StopId, assignment.Status });
    }

    [HttpGet("trips"), Authorize(Roles = "Admin,Staff")]
    [PermissionAuthorize("transport.view")]
    public async Task<IActionResult> Trips([FromQuery] DateOnly? date) => Ok(await db.TransportTrips.AsNoTracking().Where(x => !date.HasValue || x.TripDate == date.Value)
        .OrderByDescending(x => x.TripDate).ThenBy(x => x.Direction).Select(x => new { x.Id, x.RouteId, route = x.Route!.Name, x.TripDate, x.Direction, x.Status, x.StartedAtUtc, x.CompletedAtUtc, x.Notes }).Take(300).ToListAsync());

    [HttpPost("trips"), Authorize(Roles = "Admin,Staff")]
    [PermissionAuthorize("transport.manage")]
    public async Task<IActionResult> CreateTrip(TripRequest dto)
    {
        if (dto.TripDate == default || dto.TripDate < DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-1)) || dto.TripDate > DateOnly.FromDateTime(DateTime.UtcNow.AddMonths(3)) || !new[] { "Pickup", "Dropoff" }.Contains(dto.Direction) || dto.Notes?.Length > 500)
            return BadRequest(new { message = "تاریخ یا جهت سفر معتبر نیست." });
        if (!await db.TransportRoutes.AnyAsync(x => x.Id == dto.RouteId && x.IsActive)) return NotFound(new { message = "مسیر فعال یافت نشد." });
        if (await db.TransportTrips.AnyAsync(x => x.RouteId == dto.RouteId && x.TripDate == dto.TripDate && x.Direction == dto.Direction)) return Conflict(new { message = "برای این مسیر و تاریخ، سفر قبلاً ایجاد شده است." });
        var trip = new TransportTrip { RouteId = dto.RouteId, TripDate = dto.TripDate, Direction = dto.Direction, Notes = dto.Notes?.Trim() };
        db.TransportTrips.Add(trip); await db.SaveChangesAsync(); return Ok(new { trip.Id, trip.Status, trip.TripDate, trip.Direction });
    }

    [HttpPatch("trips/{id:int}/status"), Authorize(Roles = "Admin,Staff")]
    [PermissionAuthorize("transport.manage")]
    public async Task<IActionResult> UpdateTripStatus(int id, TripStatusRequest dto)
    {
        if (!new[] { "Planned", "InProgress", "Completed", "Cancelled" }.Contains(dto.Status)) return BadRequest(new { message = "وضعیت سفر معتبر نیست." });
        var trip = await db.TransportTrips.FindAsync(id); if (trip is null) return NotFound();
        if (trip.Status == "Completed" || trip.Status == "Cancelled") return Conflict(new { message = "سفر پایان‌یافته یا لغوشده قابل تغییر نیست." });
        if (trip.Status == "Planned" && dto.Status == "Completed" || trip.Status == "InProgress" && dto.Status == "Planned")
            return Conflict(new { message = "تغییر وضعیت سفر با ترتیب مجاز سازگار نیست." });
        if (dto.Notes?.Length > 500) return BadRequest(new { message = "یادداشت بیش از حد طولانی است." });
        trip.Status = dto.Status;
        if (dto.Status == "InProgress") trip.StartedAtUtc ??= DateTime.UtcNow;
        if (dto.Status == "Completed") { trip.StartedAtUtc ??= DateTime.UtcNow; trip.CompletedAtUtc = DateTime.UtcNow; }
        if (dto.Notes is not null) trip.Notes = dto.Notes.Trim();
        trip.UpdatedAtUtc = DateTime.UtcNow; await db.SaveChangesAsync(); return NoContent();
    }

    [HttpGet("my"), Authorize(Roles = "Parent,Student")]
    public async Task<IActionResult> MyTransport()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var query = db.StudentTransportAssignments.AsNoTracking().Where(x => x.Status == "Active" && x.StartsOn <= today && (x.EndsOn == null || x.EndsOn >= today));
        query = User.IsInRole("Student") ? query.Where(x => x.Student!.UserId == UserId) : query.Where(x => x.Student!.Guardians.Any(g => g.UserId == UserId));
        var assignments = await query.Select(x => new { x.Id, x.StudentId, student = x.Student!.FirstName + " " + x.Student.LastName, x.Direction, x.StartsOn, x.EndsOn,
            routeId = x.RouteId, route = x.Route!.Name, x.Route.DriverName, x.Route.DriverPhone, vehicle = x.Route.Vehicle!.Model, plate = x.Route.Vehicle!.PlateNumber,
            stop = x.Stop!.Name, x.Stop.PickupTime, x.Stop.Address }).ToListAsync();
        var routeIds = assignments.Select(x => x.routeId).Distinct().ToArray();
        var trips = await db.TransportTrips.AsNoTracking().Where(x => routeIds.Contains(x.RouteId) && x.TripDate >= today.AddDays(-7))
            .Select(x => new { route = x.Route!.Name, x.TripDate, x.Direction, x.Status, x.StartedAtUtc, x.CompletedAtUtc }).OrderByDescending(x => x.TripDate).Take(30).ToListAsync();
        return Ok(new { assignments, trips });
    }

    private IQueryable<AssignmentListItem> AssignmentQuery() => db.StudentTransportAssignments.AsNoTracking()
        .Select(x => new AssignmentListItem(x.Id, x.StudentId, x.Student!.FirstName + " " + x.Student.LastName, x.Student.StudentNumber, x.RouteId, x.Route!.Name, x.StopId, x.Stop!.Name, x.Stop.PickupTime, x.Direction, x.StartsOn, x.EndsOn, x.Status, x.Notes, x.CreatedAtUtc));
}

public sealed record AssignmentListItem(int Id, int StudentId, string Student, string StudentNumber, int RouteId, string Route, int StopId, string Stop, string PickupTime, string Direction, DateOnly StartsOn, DateOnly? EndsOn, string Status, string? Notes, DateTime CreatedAtUtc);
public sealed record VehicleRequest(string PlateNumber, string Model, int Capacity, string? Notes);
public sealed record StopRequest(string Name, int Sequence, string PickupTime, string? Address);
public sealed record RouteRequest(string Name, string Direction, string DriverName, string? DriverPhone, int VehicleId, List<StopRequest> Stops);
public sealed record AssignmentRequest(int StudentId, int RouteId, int StopId, string Direction, DateOnly StartsOn, DateOnly? EndsOn, string? Notes);
public sealed record TripRequest(int RouteId, DateOnly TripDate, string Direction, string? Notes);
public sealed record TripStatusRequest(string Status, string? Notes);
