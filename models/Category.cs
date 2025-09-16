using TruYum.Api.Models;

namespace TruYum.models
{
    public class Category
    {
        public int Id { get; set; }   // ✅ EF needs this as PK
        public string Name { get; set; } = string.Empty;

        public ICollection<MenuItem> MenuItems { get; set; } = new List<MenuItem>();
    }

}
