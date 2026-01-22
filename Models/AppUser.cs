using Microsoft.AspNetCore.Identity;

namespace BookLibraryApi.Models
{
    public class AppUser : IdentityUser
    {
        public string? Name { get; set; }  // New field for user's name
        public ICollection<ReadingList> ReadingLists { get; set; } = new List<ReadingList>();
        public ICollection<Review> Reviews { get; set; } = new List<Review>();
    }
}