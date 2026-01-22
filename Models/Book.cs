using System.ComponentModel.DataAnnotations;

namespace BookLibraryApi.Models
{
    public class Book
    {
        [Key]
        public string Id { get; set; } = string.Empty;  // Google Books ID
        public string Title { get; set; } = string.Empty;
        public string Author { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string CoverUrl { get; set; } = string.Empty;
        public ICollection<ReadingListItem> ReadingListItems { get; set; } = new List<ReadingListItem>();
        public ICollection<Review> Reviews { get; set; } = new List<Review>();
    }
}