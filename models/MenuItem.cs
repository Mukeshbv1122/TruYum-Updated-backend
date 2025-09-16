using TruYum.models;

namespace TruYum.Api.Models
{
    public class MenuItem
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        public decimal Price { get; set; }

        public bool Active { get; set; }   // ✅ renamed

        public DateTime LaunchDate { get; set; }

        public string ImageUrl { get; set; } = string.Empty;

        public bool Veg { get; set; }

        // Foreign key
        public int CategoryId { get; set; }
        public Category? Category { get; set; }
    }
}
