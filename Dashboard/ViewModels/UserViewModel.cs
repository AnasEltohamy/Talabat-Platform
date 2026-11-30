namespace Dashboard.ViewModels
{
    public class UserViewModel
    {
        public string Id { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;

        // "" means a normal store customer (no dashboard access)
        public string Role { get; set; } = string.Empty;
    }
}