using System.ComponentModel.DataAnnotations;

namespace Dashboard.ViewModels
{
    public class ProductViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Name is required")]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Description is required")]
        [StringLength(1000)]
        public string Description { get; set; } = string.Empty;

        [Range(0.01, 1000000, ErrorMessage = "Price must be greater than 0")]
        public decimal Price { get; set; }

        [Display(Name = "Brand")]
        [Range(1, int.MaxValue, ErrorMessage = "Select a brand")]
        public int BrandId { get; set; }

        [Display(Name = "Type")]
        [Range(1, int.MaxValue, ErrorMessage = "Select a type")]
        public int TypeId { get; set; }

        // Upload (required on Create, optional on Edit)
        public IFormFile? Image { get; set; }

        // Stored path, e.g. images/products/xxx.png
        public string? PictureUrl { get; set; }

        // For display only
        public string? BrandName { get; set; }
        public string? TypeName { get; set; }
    }
}