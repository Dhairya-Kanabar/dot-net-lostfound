using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace LostAndFoundSystem.Models
{
    public class ApplicationUser : IdentityUser
    {
        [Required]
        [StringLength(100)]
        public string FullName { get; set; } = string.Empty;

        [StringLength(100)]
        public string? Department { get; set; }

        [Required]
        public string UserType { get; set; } = "Student"; // Student or Staff

        public DateTime CreatedDate { get; set; } = DateTime.Now;

        // Navigation properties
        public virtual ICollection<LostItem> LostItems { get; set; } = new List<LostItem>();
        public virtual ICollection<FoundItem> FoundItems { get; set; } = new List<FoundItem>();
        public virtual ICollection<Claim> Claims { get; set; } = new List<Claim>();
    }
}
