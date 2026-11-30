using System.ComponentModel.DataAnnotations;

namespace Dashboard.ViewModels
{
    // Used for both Brands and Types (they only have Id + Name)
    public class LookupViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Name is required")]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;
    }
}