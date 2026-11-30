using System.ComponentModel.DataAnnotations;

namespace Dashboard.ViewModels
{
    public class UserFormViewModel
    {
        public string? Id { get; set; }

        [Required(ErrorMessage = "Display name is required")]
        [StringLength(100)]
        [Display(Name = "Display name")]
        public string DisplayName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email is required")]
        [EmailAddress(ErrorMessage = "Invalid email address")]
        public string Email { get; set; } = string.Empty;

        // Required on Create only (checked in the controller)
        [DataType(DataType.Password)]
        public string? Password { get; set; }

        public string Role { get; set; } = string.Empty;
    }
}