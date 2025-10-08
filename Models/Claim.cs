using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LostAndFoundSystem.Models
{
    public class Claim
    {
        public int Id { get; set; }

        public int? LostItemId { get; set; }

        public int? FoundItemId { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;

        [Required]
        [StringLength(500)]
        public string Message { get; set; } = string.Empty;

        public DateTime ClaimDate { get; set; } = DateTime.Now;

        [Required]
        [StringLength(20)]
        public string Status { get; set; } = "Pending"; // Pending, Approved, Rejected

        public string? AdminNotes { get; set; }

        public DateTime? ReviewedDate { get; set; }

        // Navigation properties
        [ForeignKey("LostItemId")]
        public virtual LostItem? LostItem { get; set; }

        [ForeignKey("FoundItemId")]
        public virtual FoundItem? FoundItem { get; set; }

        [ForeignKey("UserId")]
        public virtual ApplicationUser? User { get; set; }
    }
}
