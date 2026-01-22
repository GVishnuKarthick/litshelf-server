namespace BookLibraryApi.Models
{
    public class Review
    {
        public int Id { get; set; }
        public string BookId { get; set; } = string.Empty;
        public Book? Book { get; set; }
        public string UserId { get; set; } = string.Empty;
        public AppUser? User { get; set; }
        public int Rating { get; set; }  // 1-5
        public string Comment { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }
}