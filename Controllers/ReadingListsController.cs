using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Hangfire;
using System.Security.Claims;
using BookLibraryApi.Data;
using BookLibraryApi.Models;
using BookLibraryApi.Services;
using Microsoft.Extensions.Logging;

namespace BookLibraryApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class ReadingListsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly IBackgroundJobClient _backgroundJobs;
        private readonly ILogger<ReadingListsController> _logger;

        public ReadingListsController(
            ApplicationDbContext context,
            IBackgroundJobClient backgroundJobs,
            ILogger<ReadingListsController> logger)
        {
            _context = context;
            _backgroundJobs = backgroundJobs;
            _logger = logger;
        }
 
       // ===================== GET ALL LISTS =====================
[HttpGet]
public async Task<IActionResult> GetLists()
{
    try
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
        if (userIdClaim == null || string.IsNullOrEmpty(userIdClaim.Value))
        {
            _logger.LogWarning("No user ID claim found in token");
            return Unauthorized(new { message = "User not authenticated" });
        }

        var userId = userIdClaim.Value;

        // FIXED: Eager load Items + Book navigation properties
        var lists = await _context.ReadingLists
            .Where(l => l.UserId == userId)
            .Include(l => l.Items)           // Load all ReadingListItems
                .ThenInclude(i => i.Book)    // Load the full Book entity for each item
            .Select(l => new
            {
                Id = l.Id,
                Name = l.Name,
                Description = l.Description,
                Items = l.Items.Select(i => new
                {
                    Id = i.Id,
                    BookId = i.BookId,
                    Book = i.Book != null ? new   // Send full book object
                    {
                        Id = i.Book.Id,
                        Title = i.Book.Title,
                        Author = i.Book.Author,
                        CoverUrl = i.Book.CoverUrl,
                        // Add more fields if needed later
                    } : null,
                    Progress = i.Progress,
                    ReminderEnabled = i.ReminderEnabled
                }).ToList()
            })
            .ToListAsync();

        return Ok(lists);
    }
    catch (Exception ex)
    {
        _logger.LogError(ex, "Error fetching reading lists");
        return StatusCode(500, new { message = "Server error while loading lists", detail = ex.Message });
    }
}
        // ===================== CREATE LIST =====================
        [HttpPost]
        public async Task<IActionResult> CreateList([FromBody] CreateListModel model)
        {
            if (string.IsNullOrWhiteSpace(model.Name))
                return BadRequest(new { message = "List name is required" });

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
                return Unauthorized();

            var list = new ReadingList
            {
                Name = model.Name.Trim(),
                Description = model.Description ?? "",
                UserId = userId
            };

            _context.ReadingLists.Add(list);
            await _context.SaveChangesAsync();

            return Ok(list);
        }

        // ===================== ADD ITEM =====================
        [HttpPost("item")]
        public async Task<IActionResult> AddItem([FromBody] AddItemModel model)
        {
            if (model.ReadingListId <= 0 || string.IsNullOrEmpty(model.BookId))
                return BadRequest();

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
                return Unauthorized();

            var list = await _context.ReadingLists
                .FirstOrDefaultAsync(l => l.Id == model.ReadingListId && l.UserId == userId);

            if (list == null)
                return NotFound(new { message = "Reading list not found" });

            var book = await _context.Books.FindAsync(model.BookId);
            if (book == null)
            {
                book = new Book
                {
                    Id = model.BookId,
                    Title = model.BookTitle ?? "Unknown Book",
                    Author = model.BookAuthor ?? "Unknown",
                    CoverUrl = model.BookCoverUrl ?? "",
                    Description = ""
                };
                _context.Books.Add(book);
                await _context.SaveChangesAsync();
            }

            var item = new ReadingListItem
            {
                ReadingListId = model.ReadingListId,
                BookId = model.BookId,
                Progress = 0,
                ReminderEnabled = false
            };

            _context.ReadingListItems.Add(item);
            await _context.SaveChangesAsync();

            return Ok(new
            {
                item.Id,
                item.ReadingListId,
                item.BookId,
                book.Title,
                book.CoverUrl,
                item.Progress,
                item.ReminderEnabled
            });
        }

        // ===================== DELETE LIST =====================
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteList(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
                return Unauthorized();

            var list = await _context.ReadingLists
                .Include(l => l.Items)
                .FirstOrDefaultAsync(l => l.Id == id && l.UserId == userId);

            if (list == null)
                return NotFound();

            _context.ReadingListItems.RemoveRange(list.Items);
            _context.ReadingLists.Remove(list);

            await _context.SaveChangesAsync();

            return NoContent(); // 204
        }

        // ===================== DELETE ITEM =====================
        [HttpDelete("item/{itemId}")]
        public async Task<IActionResult> DeleteItem(int itemId)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
                return Unauthorized();

            var item = await _context.ReadingListItems
                .Include(i => i.ReadingList)
                .FirstOrDefaultAsync(i =>
                    i.Id == itemId &&
                    i.ReadingList.UserId == userId);

            if (item == null)
                return NotFound();

            _context.ReadingListItems.Remove(item);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        // ===================== DTOs =====================
        public class ReadingListDto
        {
            public int Id { get; set; }
            public string Name { get; set; }
            public string? Description { get; set; }
            public List<ReadingListItemDto> Items { get; set; } = new();
        }

        public class ReadingListItemDto
        {
            public int Id { get; set; }
            public string BookId { get; set; }
            public string? BookTitle { get; set; }
            public string? BookCoverUrl { get; set; }
            public int Progress { get; set; }
            public bool ReminderEnabled { get; set; }
        }

        // ===================== REQUEST MODELS =====================
        public class CreateListModel
        {
            public string Name { get; set; } = string.Empty;
            public string? Description { get; set; }
        }

        public class AddItemModel
        {
            public int ReadingListId { get; set; }
            public string BookId { get; set; }
            public string? BookTitle { get; set; }
            public string? BookAuthor { get; set; }
            public string? BookCoverUrl { get; set; }
        }
    }
}
