using DaneshSchool.API.Security;
using System.Security.Claims;
using DaneshSchool.Domain.Entities;
using DaneshSchool.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DaneshSchool.API.Controllers;

[ApiController, Route("api/resources"), Authorize]
[PermissionAuthorize("resources.view")]
public sealed class ResourcesController(SchoolDbContext db) : ControllerBase
{
    private int UserId => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

    [HttpGet("overview")]
    public async Task<IActionResult> Overview()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        return Ok(new {
            books = await db.LibraryBooks.CountAsync(x => x.IsActive),
            borrowed = await db.BookLoans.CountAsync(x => x.Status == "Borrowed"),
            overdue = await db.BookLoans.CountAsync(x => x.Status == "Borrowed" && x.DueOn < today),
            inventoryItems = await db.InventoryItems.CountAsync(x => x.IsActive),
            lowStock = await db.InventoryItems.CountAsync(x => x.IsActive && x.QuantityOnHand <= x.ReorderLevel)
        });
    }

    [HttpGet("books")]
    public async Task<IActionResult> Books() => Ok(await db.LibraryBooks.AsNoTracking().Where(x => x.IsActive).OrderBy(x => x.Title)
        .Select(x => new { x.Id, x.Isbn, x.Title, x.Author, x.Category, x.Language, x.TotalCopies, x.AvailableCopies }).ToListAsync());

    [HttpPost("books")]
    public async Task<IActionResult> CreateBook(BookRequest dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Isbn) || dto.Isbn.Length > 30 || string.IsNullOrWhiteSpace(dto.Title) || dto.Title.Length > 250 || dto.Author?.Length > 180 || dto.Category?.Length > 100 || dto.TotalCopies is < 1 or > 10000 || !new[] { "fa", "en", "de", "other" }.Contains(dto.Language))
            return BadRequest(new { message = "اطلاعات کتاب معتبر نیست." });
        var isbn = dto.Isbn.Trim();
        if (await db.LibraryBooks.AnyAsync(x => x.Isbn == isbn)) return Conflict(new { message = "ISBN قبلاً ثبت شده است." });
        var book = new LibraryBook { Isbn = isbn, Title = dto.Title.Trim(), Author = dto.Author?.Trim() ?? "", Category = dto.Category?.Trim() ?? "General", Language = dto.Language, TotalCopies = dto.TotalCopies, AvailableCopies = dto.TotalCopies };
        db.LibraryBooks.Add(book); await db.SaveChangesAsync();
        return Ok(new { book.Id, book.Isbn, book.Title, book.TotalCopies, book.AvailableCopies });
    }

    [HttpGet("loans")]
    public async Task<IActionResult> Loans() => Ok(await db.BookLoans.AsNoTracking().Include(x => x.Book).Include(x => x.Student)
        .OrderByDescending(x => x.CreatedAtUtc).Take(1000).Select(x => new { x.Id, x.BookId, book = x.Book!.Title, x.StudentId, student = x.Student!.FirstName + " " + x.Student.LastName, x.BorrowedOn, x.DueOn, x.ReturnedOn, x.Status, overdue = x.Status == "Borrowed" && x.DueOn < DateOnly.FromDateTime(DateTime.UtcNow) }).ToListAsync());

    [HttpPost("loans")]
    public async Task<IActionResult> IssueBook(LoanRequest dto)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        if (dto.DueOn < today) return BadRequest(new { message = "تاریخ سررسید نمی‌تواند قبل از امروز باشد." });
        var book = await db.LibraryBooks.SingleOrDefaultAsync(x => x.Id == dto.BookId && x.IsActive);
        var student = await db.Students.SingleOrDefaultAsync(x => x.Id == dto.StudentId && x.IsActive);
        if (book is null || student is null) return BadRequest(new { message = "کتاب یا دانش‌آموز فعال یافت نشد." });
        if (book.AvailableCopies < 1) return Conflict(new { message = "نسخه قابل امانت موجود نیست." });
        var outstanding = await db.BookLoans.CountAsync(x => x.StudentId == dto.StudentId && x.Status == "Borrowed");
        if (outstanding >= 5) return Conflict(new { message = "هر دانش‌آموز حداکثر می‌تواند پنج کتاب امانت داشته باشد." });
        book.AvailableCopies--;
        var loan = new BookLoan { BookId = book.Id, StudentId = student.Id, BorrowedOn = today, DueOn = dto.DueOn, IssuedByUserId = UserId };
        db.BookLoans.Add(loan); await db.SaveChangesAsync();
        return Ok(new { loan.Id, loan.Status, book.AvailableCopies });
    }

    [HttpPost("loans/{id:int}/return")]
    public async Task<IActionResult> ReturnBook(int id)
    {
        var loan = await db.BookLoans.Include(x => x.Book).SingleOrDefaultAsync(x => x.Id == id);
        if (loan is null) return NotFound();
        if (loan.Status != "Borrowed") return Conflict(new { message = "این امانت قبلاً بسته شده است." });
        loan.Status = "Returned"; loan.ReturnedOn = DateOnly.FromDateTime(DateTime.UtcNow); loan.Book!.AvailableCopies++;
        await db.SaveChangesAsync(); return Ok(new { loan.Id, loan.Status, loan.ReturnedOn, loan.Book.AvailableCopies });
    }

    [HttpGet("inventory")]
    public async Task<IActionResult> Inventory() => Ok(await db.InventoryItems.AsNoTracking().Where(x => x.IsActive).OrderBy(x => x.Name)
        .Select(x => new { x.Id, x.Sku, x.Name, x.Category, x.Unit, x.QuantityOnHand, x.ReorderLevel, x.UnitCost, lowStock = x.QuantityOnHand <= x.ReorderLevel }).ToListAsync());

    [HttpPost("inventory")]
    public async Task<IActionResult> CreateItem(InventoryItemRequest dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Sku) || dto.Sku.Length > 50 || string.IsNullOrWhiteSpace(dto.Name) || dto.Name.Length > 200 || dto.Category?.Length > 100 || dto.Unit?.Length > 30 || dto.InitialQuantity < 0 || dto.ReorderLevel < 0 || dto.UnitCost < 0)
            return BadRequest(new { message = "اطلاعات کالا معتبر نیست." });
        var sku = dto.Sku.Trim().ToUpperInvariant();
        if (await db.InventoryItems.AnyAsync(x => x.Sku == sku)) return Conflict(new { message = "کد کالا تکراری است." });
        var item = new InventoryItem { Sku = sku, Name = dto.Name.Trim(), Category = dto.Category?.Trim() ?? "General", Unit = dto.Unit?.Trim() ?? "pcs", QuantityOnHand = dto.InitialQuantity, ReorderLevel = dto.ReorderLevel, UnitCost = dto.UnitCost };
        db.InventoryItems.Add(item);
        if (dto.InitialQuantity > 0) db.InventoryMovements.Add(new InventoryMovement { Item = item, MovementType = "Receipt", Quantity = dto.InitialQuantity, BalanceAfter = dto.InitialQuantity, Reference = "OPENING", RecordedByUserId = UserId, Notes = "Opening balance" });
        await db.SaveChangesAsync(); return Ok(new { item.Id, item.Sku, item.Name, item.QuantityOnHand });
    }

    [HttpPost("inventory/{id:int}/movements")]
    public async Task<IActionResult> MoveStock(int id, StockMovementRequest dto)
    {
        if (dto.Quantity <= 0 || dto.Quantity > 1000000 || !new[] { "Receipt", "Issue", "Adjustment" }.Contains(dto.MovementType) || dto.Reference?.Length > 100 || dto.Notes?.Length > 500)
            return BadRequest(new { message = "اطلاعات گردش موجودی معتبر نیست." });
        var item = await db.InventoryItems.SingleOrDefaultAsync(x => x.Id == id && x.IsActive);
        if (item is null) return NotFound();
        var delta = dto.MovementType == "Receipt" ? dto.Quantity : dto.MovementType == "Issue" ? -dto.Quantity : dto.Quantity - item.QuantityOnHand;
        if (item.QuantityOnHand + delta < 0) return Conflict(new { message = "موجودی برای خروج کافی نیست." });
        item.QuantityOnHand += delta;
        db.InventoryMovements.Add(new InventoryMovement { ItemId = item.Id, MovementType = dto.MovementType, Quantity = dto.Quantity, BalanceAfter = item.QuantityOnHand, Reference = dto.Reference?.Trim() ?? "", Notes = dto.Notes?.Trim(), RecordedByUserId = UserId });
        await db.SaveChangesAsync(); return Ok(new { item.Id, item.QuantityOnHand });
    }

    [HttpGet("inventory/{id:int}/movements")]
    public async Task<IActionResult> Movements(int id) => Ok(await db.InventoryMovements.AsNoTracking().Where(x => x.ItemId == id).OrderByDescending(x => x.CreatedAtUtc).Take(500)
        .Select(x => new { x.Id, x.MovementType, x.Quantity, x.BalanceAfter, x.Reference, x.Notes, x.CreatedAtUtc }).ToListAsync());
}

public sealed record BookRequest(string Isbn, string Title, string? Author, string? Category, string Language, int TotalCopies);
public sealed record LoanRequest(int BookId, int StudentId, DateOnly DueOn);
public sealed record InventoryItemRequest(string Sku, string Name, string? Category, string? Unit, decimal InitialQuantity, decimal ReorderLevel, decimal UnitCost);
public sealed record StockMovementRequest(string MovementType, decimal Quantity, string? Reference, string? Notes);
