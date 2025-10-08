using System.ComponentModel.DataAnnotations;

namespace LostAndFoundSystem.Models
{
    public class Category
    {
        public int Id { get; set; }

        [Required]
        [StringLength(50)]
        public string Name { get; set; } = string.Empty;

        [StringLength(200)]
        public string? Description { get; set; }

        public bool IsActive { get; set; } = true;

        // Navigation properties
        public virtual ICollection<LostItem> LostItems { get; set; } = new List<LostItem>();
        public virtual ICollection<FoundItem> FoundItems { get; set; } = new List<FoundItem>();
    }
}
