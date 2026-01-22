using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Net.Http;
using System.Text.Json;
using System.Linq;
using BookLibraryApi.Data;
using BookLibraryApi.Models;
using Microsoft.EntityFrameworkCore;

namespace BookLibraryApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class BooksController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _config;

        public BooksController(ApplicationDbContext context, IHttpClientFactory httpClientFactory, IConfiguration config)
        {
            _context = context;
            _httpClientFactory = httpClientFactory;
            _config = config;
        }

[AllowAnonymous]
[HttpGet("search")]
public async Task<IActionResult> Search([FromQuery] string q)
{
    var searchQuery = q?.Trim();

    // Fix 1: Early return for empty/invalid query
    if (string.IsNullOrWhiteSpace(searchQuery))
    {
        return Ok(new List<object>()); // Return empty array instead of error
    }

    try
    {
        var client = _httpClientFactory.CreateClient();
        client.Timeout = TimeSpan.FromSeconds(30);

        var apiKey = _config["GoogleBooksApi:ApiKey"];
        var baseUrl = _config["GoogleBooksApi:BaseUrl"] ?? "https://www.googleapis.com/books/v1/volumes";

        // Fix 2: Properly encode query
        var encodedQuery = Uri.EscapeDataString(searchQuery);
        var url = string.IsNullOrEmpty(apiKey)
            ? $"{baseUrl}?q={encodedQuery}&maxResults=40"
            : $"{baseUrl}?q={encodedQuery}&key={apiKey}&maxResults=40";

        var response = await client.GetAsync(url);

        if (!response.IsSuccessStatusCode)
        {
            var errorContent = await response.Content.ReadAsStringAsync();
            Console.WriteLine($"Google Books error: {response.StatusCode} - {errorContent}");
            return StatusCode((int)response.StatusCode, new { message = "Google Books API error", details = errorContent });
        }

        var content = await response.Content.ReadAsStringAsync();
        var json = JsonDocument.Parse(content);

        if (!json.RootElement.TryGetProperty("items", out var itemsElement))
        {
            return Ok(new List<object>());
        }

        var books = new List<object>();

        foreach (var item in itemsElement.EnumerateArray())
        {
            try
            {
                var volumeInfo = item.GetProperty("volumeInfo");
                books.Add(new
                {
                    id = item.GetProperty("id").GetString(),
                    title = volumeInfo.GetProperty("title").GetString(),
                    author = volumeInfo.TryGetProperty("authors", out var authors) && authors.GetArrayLength() > 0 
                        ? authors[0].GetString() : "Unknown",
                    description = volumeInfo.TryGetProperty("description", out var desc) ? desc.GetString() : "",
                    coverUrl = volumeInfo.TryGetProperty("imageLinks", out var images) && images.TryGetProperty("thumbnail", out var thumb)
                        ? thumb.GetString()?.Replace("http://", "https://") : "",
                    previewLink = volumeInfo.TryGetProperty("previewLink", out var preview) ? preview.GetString() : "",
                    infoLink = volumeInfo.TryGetProperty("infoLink", out var info) ? info.GetString() : "",
                    averageRating = volumeInfo.TryGetProperty("averageRating", out var rating) ? rating.GetDouble() : 0
                });
            }
            catch { continue; }
        }

        return Ok(books);
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Search endpoint error: {ex.Message}");
        return StatusCode(500, new { message = "Internal server error", details = ex.Message });
    }
}

        [AllowAnonymous]
        [HttpGet("discover")]
        public async Task<IActionResult> Discover(string category = "fiction", int maxResults = 20)
        {
            try
            {
                var client = _httpClientFactory.CreateClient();
                client.Timeout = TimeSpan.FromSeconds(30);
                
                var apiKey = _config["GoogleBooksApi:ApiKey"];
                var baseUrl = _config["GoogleBooksApi:BaseUrl"] ?? "https://www.googleapis.com/books/v1/volumes";
                
                if (string.IsNullOrEmpty(baseUrl))
                {
                    return StatusCode(500, new { Message = "Google Books API base URL not configured" });
                }

                // API key is optional
                var url = string.IsNullOrEmpty(apiKey)
                    ? $"{baseUrl}?q=subject:{Uri.EscapeDataString(category)}&maxResults={maxResults}&orderBy=newest"
                    : $"{baseUrl}?q=subject:{Uri.EscapeDataString(category)}&key={apiKey}&maxResults={maxResults}&orderBy=newest";
                
                var response = await client.GetAsync(url);
                if (!response.IsSuccessStatusCode)
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    // Check if it's an API not enabled error
                    try
                    {
                        var errorJson = JsonDocument.Parse(errorContent);
                        if (errorJson.RootElement.TryGetProperty("error", out var errorObj))
                        {
                            var errorMessage = errorObj.TryGetProperty("message", out var msg) ? msg.GetString() : "Unknown error";
                            if (errorMessage != null && errorMessage.Contains("not been used") && errorMessage.Contains("disabled"))
                            {
                                return StatusCode(500, new { 
                                    Message = "Google Books API is not enabled for your project. Please enable it at: https://console.developers.google.com/apis/api/books.googleapis.com/overview",
                                    Details = errorMessage,
                                    HelpUrl = "https://console.developers.google.com/apis/api/books.googleapis.com/overview"
                                });
                            }
                        }
                    }
                    catch { }
                    return StatusCode((int)response.StatusCode, new { Message = $"Google Books API error: {response.StatusCode}", Details = errorContent });
                }

                var content = await response.Content.ReadAsStringAsync();
                var json = JsonDocument.Parse(content);
                
                if (!json.RootElement.TryGetProperty("items", out var itemsElement))
                {
                    return Ok(new List<object>());
                }

                var items = itemsElement.EnumerateArray();
                var books = new List<object>();

                foreach (var item in items)
                {
                    try
                    {
                        var volumeInfo = item.GetProperty("volumeInfo");
                        var idElement = item.GetProperty("id");
                        var titleElement = volumeInfo.GetProperty("title");
                        var title = titleElement.GetString() ?? "";
                        var author = volumeInfo.TryGetProperty("authors", out var authors) && authors.GetArrayLength() > 0 
                            ? authors[0].GetString() ?? "" 
                            : "";

                        // Get preview link and access info for reading
                        var previewLink = volumeInfo.TryGetProperty("previewLink", out var preview) ? preview.GetString() ?? "" : "";
                        var infoLink = volumeInfo.TryGetProperty("infoLink", out var info) ? info.GetString() ?? "" : "";
                        
                        // Get access info for reading
                        var accessInfo = item.TryGetProperty("accessInfo", out var access) ? access : default;
                        var webReaderLink = default(string);
                        var epubLink = default(string);
                        var pdfLink = default(string);
                        
                        if (accessInfo.ValueKind != System.Text.Json.JsonValueKind.Null)
                        {
                            if (accessInfo.TryGetProperty("webReaderLink", out var webReader))
                                webReaderLink = webReader.GetString();
                            if (accessInfo.TryGetProperty("epub", out var epub) && epub.TryGetProperty("acsTokenLink", out var epubToken))
                                epubLink = epubToken.GetString();
                            if (accessInfo.TryGetProperty("pdf", out var pdf) && pdf.TryGetProperty("acsTokenLink", out var pdfToken))
                                pdfLink = pdfToken.GetString();
                        }

                        books.Add(new {
                            id = idElement.GetString() ?? "",
                            title = title,
                            author = author,
                            description = volumeInfo.TryGetProperty("description", out var desc) ? desc.GetString() ?? "" : "",
                            coverUrl = volumeInfo.TryGetProperty("imageLinks", out var images) && images.TryGetProperty("thumbnail", out var thumb) 
                                ? thumb.GetString()?.Replace("http://", "https://") ?? "" 
                                : "",
                            previewLink = previewLink,
                            infoLink = infoLink,
                            webReaderLink = webReaderLink ?? "",
                            epubLink = epubLink ?? "",
                            pdfLink = pdfLink ?? "",
                            pageCount = volumeInfo.TryGetProperty("pageCount", out var pages) ? pages.GetInt32() : 0,
                            publishedDate = volumeInfo.TryGetProperty("publishedDate", out var date) ? date.GetString() ?? "" : "",
                            publisher = volumeInfo.TryGetProperty("publisher", out var pub) ? pub.GetString() ?? "" : "",
                            categories = volumeInfo.TryGetProperty("categories", out var cats) 
                                ? cats.EnumerateArray().Select(c => c.GetString()).Where(s => !string.IsNullOrEmpty(s)).Select(s => s!).ToList()
                                : new List<string>(),
                            averageRating = volumeInfo.TryGetProperty("averageRating", out var rating) ? rating.GetDouble() : 0.0,
                            ratingsCount = volumeInfo.TryGetProperty("ratingsCount", out var count) ? count.GetInt32() : 0
                        });
                    }
                    catch (Exception)
                    {
                        // Skip invalid items but continue processing
                        continue;
                    }
                }

                return Ok(books);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in Discover endpoint: {ex.Message}");
                return StatusCode(500, new { Message = "Error discovering books", Details = ex.Message });
            }
        }

        [HttpPost("add")]
        [Authorize]
        public async Task<IActionResult> AddBook([FromBody] Book book)
        {
            if (string.IsNullOrWhiteSpace(book.Id) || string.IsNullOrWhiteSpace(book.Title))
            {
                return BadRequest(new { Message = "Book Id and Title are required" });
            }

            // Check if book already exists
            var existingBook = await _context.Books.FirstOrDefaultAsync(b => b.Id == book.Id);
            if (existingBook != null)
            {
                // Book already exists, return it (don't treat as error)
                return Ok(existingBook);
            }
            
            // Ensure required fields have defaults
            if (string.IsNullOrEmpty(book.Author)) book.Author = "Unknown";
            if (string.IsNullOrEmpty(book.Description)) book.Description = "";
            if (string.IsNullOrEmpty(book.CoverUrl)) book.CoverUrl = "";
            
            _context.Books.Add(book);
            await _context.SaveChangesAsync();
            return Ok(book);
        }

        [HttpGet("recommendations")]
        public async Task<IActionResult> GetRecommendations()
        {
            var recs = await _context.Reviews
                .GroupBy(r => r.BookId)
                .Select(g => new Recommendation { BookId = g.Key, Score = g.Average(r => r.Rating) })
                .OrderByDescending(r => r.Score)
                .Take(5)
                .ToListAsync();
            return Ok(recs);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetBook(string id)
        {
            var book = await _context.Books
                .Include(b => b.Reviews)
                .Include(b => b.ReadingListItems)
                .FirstOrDefaultAsync(b => b.Id == id);
            
            if (book == null) return NotFound("Book not found");
            return Ok(book);
        }

        [HttpGet]
        public async Task<IActionResult> GetAllBooks()
        {
            var books = await _context.Books.ToListAsync();
            return Ok(books);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateBook(string id, [FromBody] Book book)
        {
            if (string.IsNullOrWhiteSpace(book.Title))
            {
                return BadRequest("Title is required");
            }

            var existingBook = await _context.Books.FindAsync(id);
            if (existingBook == null) return NotFound("Book not found");

            existingBook.Title = book.Title;
            existingBook.Author = book.Author;
            existingBook.Description = book.Description;
            existingBook.CoverUrl = book.CoverUrl;

            await _context.SaveChangesAsync();
            return Ok(existingBook);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteBook(string id)
        {
            var book = await _context.Books.FindAsync(id);
            if (book == null) return NotFound("Book not found");

            _context.Books.Remove(book);
            await _context.SaveChangesAsync();
            return Ok(new { message = "Book deleted successfully" });
        }

        [HttpPost("upload-cover")]
        public async Task<IActionResult> UploadCover(IFormFile file, string bookId)
        {
            if (file == null || file.Length == 0) return BadRequest("No file uploaded");

            var path = Path.Combine("wwwroot", "covers", $"{bookId}.jpg");
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);

            using (var stream = new FileStream(path, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            var book = await _context.Books.FindAsync(bookId);
            if (book == null) return NotFound("Book not found");

            book.CoverUrl = $"/covers/{bookId}.jpg";
            await _context.SaveChangesAsync();

            return Ok(book.CoverUrl);
        }
    }
}