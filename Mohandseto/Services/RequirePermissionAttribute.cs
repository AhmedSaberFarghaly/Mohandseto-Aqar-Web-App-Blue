using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Mohandseto.Models;

namespace Mohandseto.Services
{
    /// <summary>
    /// Enforces one cell of the permission grid on an action.
    ///
    /// Before this existed the grid was written to AspNetUsers.PermissionsJson and never
    /// read back, so granting or revoking a permission in either dashboard changed
    /// nothing at all — access was decided entirely by the Admin/Moderator role.
    ///
    /// Roles still apply on top: an account whose role is admin passes every check, which
    /// matches how the mobile app treats the role.
    ///
    /// Usage: [RequirePermission("properties", "edit")]
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false)]
    public sealed class RequirePermissionAttribute : Attribute, IFilterFactory
    {
        public RequirePermissionAttribute(string module, string action)
        {
            Module = module;
            Action = action;
        }

        public string Module { get; }
        public string Action { get; }

        public bool IsReusable => false;

        public IFilterMetadata CreateInstance(IServiceProvider serviceProvider) =>
            new PermissionFilter(
                Module,
                Action,
                serviceProvider.GetRequiredService<UserManager<ApplicationIdentityUser>>());

        private sealed class PermissionFilter : IAsyncAuthorizationFilter
        {
            private readonly string module;
            private readonly string action;
            private readonly UserManager<ApplicationIdentityUser> userManager;

            public PermissionFilter(
                string module,
                string action,
                UserManager<ApplicationIdentityUser> userManager)
            {
                this.module = module;
                this.action = action;
                this.userManager = userManager;
            }

            public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
            {
                if (context.HttpContext.User?.Identity?.IsAuthenticated != true)
                {
                    context.Result = new ChallengeResult();
                    return;
                }

                // The site's own role names, kept because existing accounts carry them.
                if (context.HttpContext.User.IsInRole("Admin"))
                {
                    return;
                }

                var user = await userManager.GetUserAsync(context.HttpContext.User);
                if (user is null)
                {
                    context.Result = new ChallengeResult();
                    return;
                }

                var role = context.HttpContext.User.IsInRole("Moderator")
                    ? AppPermissions.RoleModerator
                    : AppPermissions.RoleUser;

                // Accounts that predate the grid have nothing stored. Denying them would
                // lock existing moderators out of work they could do yesterday, so an
                // empty grid falls back to what the role implies. Once anything at all is
                // granted the stored grid is authoritative and the fallback stops.
                var stored = AppPermissions.Parse(user.PermissionsJson);
                var effective = AppPermissions.CountGranted(stored) == 0
                    ? AppPermissions.ForRole(role)
                    : stored;

                if (!AppPermissions.Allows(role, effective, module, action))
                {
                    context.Result = new ForbidResult();
                }
            }
        }
    }
}
