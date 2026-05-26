namespace Mohandseto.ViewModel
{
    public class UserPermissionsViewModel
    {
        public string UserId { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public string? Email { get; set; }
        public Dictionary<string, Dictionary<string, bool>> Permissions { get; set; } = new();
    }
}
