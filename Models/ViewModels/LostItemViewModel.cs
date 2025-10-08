using System.ComponentModel.DataAnnotations;

namespace LostAndFoundSystem.Models.ViewModels
{
    public class LostItemViewModel
    {
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        [Display(Name = "Item Name")]
        public string Name { get; set; } = string.Empty;

        [Required]
        [StringLength(500)]
        public string Description { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Category")]
        public int CategoryId { get; set; }

        [Required]
        [StringLength(200)]
        public string Location { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Date Lost")]
        [DataType(DataType.Date)]
        public DateTime DateLost { get; set; } = DateTime.Today;

        [Display(Name = "Upload Image")]
        public IFormFile? ImageFile { get; set; }

        public string? ImagePath { get; set; }
        public string? Status { get; set; }
    }
}
