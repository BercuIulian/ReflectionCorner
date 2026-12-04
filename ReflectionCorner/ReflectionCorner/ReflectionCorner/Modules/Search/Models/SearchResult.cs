using ReflectionCorner.Modules.Reviews.Models;

namespace ReflectionCorner.Modules.Search.Models
{
    public class SearchResult
    {
        public int Id { get; set; }
        public string Title { get; set; } = "";
        public string? Content { get; set; }
        public int? Rating { get; set; }
        public DateTime CreatedAt { get; set; }
        public string Username { get; set; } = "";
        public string ReviewTypeName { get; set; } = "";
        public ReviewType ReviewType { get; set; }
    }
}
