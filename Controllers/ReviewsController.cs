using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using BookLibraryApi.Data;
using BookLibraryApi.Models;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace BookLibraryApi.Controllers
{
[Route("api/[controller]")]
[ApiController]
[Authorize]
public class ReviewsController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public ReviewsController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet("{bookId}")]
    public async Task<IActionResult> GetReviews(string bookId)
    {
        var reviews = await _context.Reviews.Include(r => r.User).Where(r => r.BookId == bookId).ToListAsync();
        return Ok(reviews);
    }

    [HttpGet]
    public async Task<IActionResult> GetAllReviews()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var reviews = await _context.Reviews
            .Include(r => r.Book)
            .Include(r => r.User)
            .Where(r => r.UserId == userId)
            .ToListAsync();
        return Ok(reviews);
    }

    [HttpGet("my")]
    public async Task<IActionResult> GetMyReviews()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var reviews = await _context.Reviews
            .Include(r => r.Book)
            .Where(r => r.UserId == userId)
            .ToListAsync();
        return Ok(reviews);
    }

    [HttpPost]
    public async Task<IActionResult> AddReview([FromBody] Review review)
    {
        if (string.IsNullOrWhiteSpace(review.BookId))
        {
            return BadRequest("BookId is required");
        }

        if (review.Rating < 1 || review.Rating > 5)
        {
            return BadRequest("Rating must be between 1 and 5");
        }

        // Verify the book exists
        var bookExists = await _context.Books.AnyAsync(b => b.Id == review.BookId);
        if (!bookExists)
        {
            return NotFound("Book not found");
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        // Check if user already reviewed this book
        var existingReview = await _context.Reviews
            .FirstOrDefaultAsync(r => r.BookId == review.BookId && r.UserId == userId);
        
        if (existingReview != null)
        {
            return BadRequest("You have already reviewed this book");
        }

        review.UserId = userId;
        review.CreatedAt = DateTime.UtcNow;
        _context.Reviews.Add(review);
        await _context.SaveChangesAsync();
        return Ok(review);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateReview(int id, [FromBody] Review review)
    {
        if (review.Rating < 1 || review.Rating > 5)
        {
            return BadRequest("Rating must be between 1 and 5");
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var existingReview = await _context.Reviews
            .FirstOrDefaultAsync(r => r.Id == id && r.UserId == userId);
        
        if (existingReview == null) return NotFound("Review not found or access denied");

        existingReview.Rating = review.Rating;
        existingReview.Comment = review.Comment;
        await _context.SaveChangesAsync();
        return Ok(existingReview);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteReview(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var review = await _context.Reviews
            .FirstOrDefaultAsync(r => r.Id == id && r.UserId == userId);
        
        if (review == null) return NotFound("Review not found or access denied");

        _context.Reviews.Remove(review);
        await _context.SaveChangesAsync();
        return Ok(new { message = "Review deleted successfully" });
    }
    }
}