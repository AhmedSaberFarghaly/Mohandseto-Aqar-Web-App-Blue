using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Caching.Memory;
using Mohandseto.Models;

namespace Mohandseto.Services
{
    /// <summary>
    /// Keeps an open website session honest about what the CRM currently says.
    ///
    /// Suspending an account only blocked the next sign-in; whoever was already browsing
    /// carried on for the remaining life of their cookie. This ends that session instead,
    /// and refreshes the mirrored permission grid at the same time so a change made in
    /// the CRM applies without asking the user to sign in again.
    ///
    /// Only shared (Firebase-backed) accounts are checked — a website-only account has no
    /// record in the CRM to consult.
    /// </summary>
    public sealed class SharedAccountGuardFilter : IAsyncActionFilter
    {
        private readonly UserManager<ApplicationIdentityUser> userManager;
        private readonly SignInManager<ApplicationIdentityUser> signInManager;
        private readonly SharedAccountStatusService statusService;
        private readonly IMemoryCache cache;
        private readonly ILogger<SharedAccountGuardFilter> logger;

        public SharedAccountGuardFilter(
            UserManager<ApplicationIdentityUser> userManager,
            SignInManager<ApplicationIdentityUser> signInManager,
            SharedAccountStatusService statusService,
            IMemoryCache cache,
            ILogger<SharedAccountGuardFilter> logger)
        {
            this.userManager = userManager;
            this.signInManager = signInManager;
            this.statusService = statusService;
            this.cache = cache;
            this.logger = logger;
        }

        public async Task OnActionExecutionAsync(
            ActionExecutingContext context,
            ActionExecutionDelegate next)
        {
            if (context.HttpContext.User?.Identity?.IsAuthenticated != true || !statusService.IsConfigured)
            {
                await next();
                return;
            }

            try
            {
                // The user id comes from the cookie, so the common case — a known account
                // whose mirrored permissions already match — completes without touching the
                // database at all. Loading the user entity here ran a query on every request.
                var userId = userManager.GetUserId(context.HttpContext.User);
                if (string.IsNullOrWhiteSpace(userId))
                {
                    await next();
                    return;
                }

                var uid = await ResolveFirebaseUidAsync(userId);
                if (string.IsNullOrWhiteSpace(uid))
                {
                    await next();
                    return;
                }

                var status = await statusService.GetAsync(uid, context.HttpContext.RequestAborted);
                if (status is null)
                {
                    await next();
                    return;
                }

                if (status.IsSuspended)
                {
                    await signInManager.SignOutAsync();
                    cache.Remove(MirroredPermissionsKey(userId));
                    context.Result = new RedirectToActionResult(
                        "Login",
                        "Account",
                        new { suspended = true });
                    return;
                }

                // Only load and write the user row when the CRM actually changed something.
                // What was last mirrored is remembered here so the comparison itself is free.
                var current = AppPermissions.Serialize(status.Permissions);
                var mirroredKey = MirroredPermissionsKey(userId);
                if (!cache.TryGetValue(mirroredKey, out string? mirrored) ||
                    !string.Equals(mirrored, current, StringComparison.Ordinal))
                {
                    var user = await userManager.FindByIdAsync(userId);
                    if (user is not null)
                    {
                        if (!string.Equals(user.PermissionsJson, current, StringComparison.Ordinal))
                        {
                            user.PermissionsJson = current;
                            await userManager.UpdateAsync(user);
                        }

                        cache.Set(mirroredKey, current, TimeSpan.FromMinutes(30));
                    }
                }
            }
            catch (Exception ex)
            {
                // A failure here must not take the site down; the session simply continues
                // on what was last mirrored locally.
                logger.LogWarning(ex, "Shared account guard could not verify the current session");
            }

            await next();
        }

        private static string MirroredPermissionsKey(string userId) =>
            $"crm-mirrored-permissions:{userId}";

        /// <summary>
        /// The Firebase uid is stored as an external login. That is a database read, so it
        /// is cached per local user — it never changes for the life of the account.
        /// </summary>
        private async Task<string?> ResolveFirebaseUidAsync(string userId)
        {
            var key = $"firebase-uid:{userId}";
            if (cache.TryGetValue(key, out string? cached)) return cached;

            var user = await userManager.FindByIdAsync(userId);
            if (user is null) return null;

            var logins = await userManager.GetLoginsAsync(user);
            var uid = logins
                .FirstOrDefault(login => login.LoginProvider == FirebaseCustomerAuthService.LoginProvider)
                ?.ProviderKey;

            cache.Set(key, uid, TimeSpan.FromHours(12));
            return uid;
        }
    }
}
