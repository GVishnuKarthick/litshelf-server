using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using BookLibraryApi.Models;

namespace BookLibraryApi.Data
{
    public class ApplicationDbContext : IdentityDbContext<AppUser>
    {
        public DbSet<Book> Books { get; set; } = null!;
        public DbSet<ReadingList> ReadingLists { get; set; } = null!;
        public DbSet<ReadingListItem> ReadingListItems { get; set; } = null!;
        public DbSet<Review> Reviews { get; set; } = null!;

        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);
            // Owned entity example: If Book has complex type, e.g., builder.Entity<Book>().OwnsOne(b => b.Details);
        }
    }
}