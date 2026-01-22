namespace BookLibraryApi.Models
{
    public class Recommendation
    {
        public string BookId { get; set; } = string.Empty;
        public double Score { get; set; }  // Based on similar users/ratings
    }
}