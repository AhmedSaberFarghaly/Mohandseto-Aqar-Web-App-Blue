namespace Mohandseto.ViewModel
{
    public sealed class ProfileViewModel
    {
        public string Name { get; init; } = string.Empty;
        public string Email { get; init; } = string.Empty;
        public string Phone { get; init; } = string.Empty;
        public string Address { get; init; } = string.Empty;
        public string Role { get; init; } = "مستخدم";
        public bool CanAccessDashboard { get; init; }
        public bool IsSharedWithMobile { get; init; }
    }
}
