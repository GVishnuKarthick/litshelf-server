namespace BookLibraryApi.Models
{
    public class ReadingList
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;  // e.g., "To Read"
        public string Description { get; set; } = string.Empty;
        public string UserId { get; set; } = string.Empty;
        public AppUser? User { get; set; }
        public ICollection<ReadingListItem> Items { get; set; } = new List<ReadingListItem>();
    }

    public class ReadingListItem
    {
        public int Id { get; set; }
        public int ReadingListId { get; set; }
        public ReadingList? ReadingList { get; set; }
        public string BookId { get; set; } = string.Empty;
        public Book? Book { get; set; }
        public int Progress { get; set; }  // 0-100%
        public DateTime? LastUpdated { get; set; }
        public bool ReminderEnabled { get; set; }  // For Hangfire
    }
}