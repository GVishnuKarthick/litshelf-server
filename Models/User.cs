using Microsoft.AspNetCore.Identity;

namespace BookLibraryApi.Models
{
    public class User : IdentityUser
    {
         public string? Name { get; set; }
        public ICollection<ReadingList> ReadingLists { get; set; } = new List<ReadingList>();
        public ICollection<Review> Reviews { get; set; } = new List<Review>();
        
    }
}