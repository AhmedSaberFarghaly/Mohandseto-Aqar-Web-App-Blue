using System.Text.Json;

namespace Mohandseto.Services
{
    /// <summary>
    /// The permission model the mobile app stores on its own users, ported here so the
    /// website reads and enforces exactly the same shape. The CRM writes this structure
    /// into the Firestore `user` document; the mobile app and this site are both
    /// consumers of it, which is what makes one screen in the CRM govern both.
    ///
    /// The module list is a contract shared with lib/app-permissions.ts in the CRM.
    /// Renaming or adding a key on one side only would silently grant nothing, so the
    /// two lists must be changed together.
    ///
    /// The site previously kept its own shorter list (owners/feedback/lookups and no
    /// supplies, prices, lookup tables or booking requests), stored the result in
    /// AspNetUsers.PermissionsJson, and then never consulted it — granting or revoking
    /// changed nothing. Both halves of that are fixed: the list matches the app, and
    /// PermissionsGuard actually enforces it.
    /// </summary>
    public static class AppPermissions
    {
        public static readonly string[] Modules =
        [
            "dashboard", "properties", "types", "regions", "targets",
            "categories", "units", "supplies", "prices", "adSlides",
            "partners", "purchaseRequests", "marketingRequests", "bookingRequests", "users"
        ];

        public static readonly string[] Actions = ["view", "add", "edit", "delete"];

        public const string RoleUser = "user";
        public const string RoleModerator = "moderator";
        public const string RoleAdmin = "admin";

        public static readonly string[] Roles = [RoleUser, RoleModerator, RoleAdmin];

        public static int TotalPermissions => Modules.Length * Actions.Length;

        public static readonly IReadOnlyDictionary<string, string> ModuleLabels =
            new Dictionary<string, string>
            {
                ["dashboard"] = "لوحة التحكم",
                ["properties"] = "العقارات",
                ["types"] = "أنواع العقارات",
                ["regions"] = "المناطق",
                ["targets"] = "بيع / إيجار",
                ["categories"] = "فئات التوريدات",
                ["units"] = "وحدات القياس",
                ["supplies"] = "التوريدات",
                ["prices"] = "الأسعار",
                ["adSlides"] = "سلايدر الإعلانات",
                ["partners"] = "الشركاء والمكاتب",
                ["purchaseRequests"] = "طلبات الشراء",
                ["marketingRequests"] = "طلبات التسويق",
                ["bookingRequests"] = "طلبات المعاينة",
                ["users"] = "المستخدمون"
            };

        public static readonly IReadOnlyDictionary<string, string> ActionLabels =
            new Dictionary<string, string>
            {
                ["view"] = "عرض",
                ["add"] = "إضافة",
                ["edit"] = "تعديل",
                ["delete"] = "حذف"
            };

        public static readonly IReadOnlyDictionary<string, string> RoleLabels =
            new Dictionary<string, string>
            {
                [RoleUser] = "عميل",
                [RoleModerator] = "مشرف",
                [RoleAdmin] = "مدير"
            };

        /// <summary>Live data uses inconsistent casing ("User", "ADMIN"), so compare lowered.</summary>
        public static string NormalizeRole(string? value)
        {
            var role = (value ?? string.Empty).Trim().ToLowerInvariant();
            return Array.IndexOf(Roles, role) >= 0 ? role : RoleUser;
        }

        public static Dictionary<string, Dictionary<string, bool>> Empty() =>
            Modules.ToDictionary(
                module => module,
                _ => Actions.ToDictionary(action => action, _ => false));

        /// <summary>
        /// Fills in whatever the stored object is missing so callers always get a complete
        /// grid, and drops keys this model does not define instead of carrying them along.
        /// Only a real boolean true grants — "true" as a string does not.
        /// </summary>
        public static Dictionary<string, Dictionary<string, bool>> Normalize(
            Dictionary<string, Dictionary<string, bool>>? source)
        {
            var result = Empty();
            if (source is null) return result;

            foreach (var module in Modules)
            {
                if (!source.TryGetValue(module, out var row) || row is null) continue;
                foreach (var action in Actions)
                {
                    result[module][action] = row.TryGetValue(action, out var granted) && granted;
                }
            }

            return result;
        }

        public static Dictionary<string, Dictionary<string, bool>> Parse(string? json)
        {
            if (string.IsNullOrWhiteSpace(json)) return Empty();
            try
            {
                var parsed = JsonSerializer
                    .Deserialize<Dictionary<string, Dictionary<string, bool>>>(json);
                return Normalize(parsed);
            }
            catch (JsonException)
            {
                // A malformed column must not lock the site up; no grants is the safe read.
                return Empty();
            }
        }

        public static string Serialize(Dictionary<string, Dictionary<string, bool>> permissions) =>
            JsonSerializer.Serialize(Normalize(permissions));

        /// <summary>
        /// Applies the hierarchy the app's own UI uses: any write action implies view,
        /// and losing view removes the whole module.
        /// </summary>
        public static Dictionary<string, Dictionary<string, bool>> NormalizeGrant(
            Dictionary<string, Dictionary<string, bool>>? source)
        {
            var result = Normalize(source);
            foreach (var module in Modules)
            {
                var row = result[module];
                if (row["add"] || row["edit"] || row["delete"]) row["view"] = true;
                if (!row["view"])
                {
                    foreach (var action in Actions) row[action] = false;
                }
            }

            return result;
        }

        /// <summary>Role presets — a starting point; individual toggles still win.</summary>
        public static Dictionary<string, Dictionary<string, bool>> ForRole(string? role)
        {
            var normalized = NormalizeRole(role);
            var result = Empty();

            if (normalized == RoleAdmin)
            {
                foreach (var module in Modules)
                {
                    foreach (var action in Actions) result[module][action] = true;
                }

                return result;
            }

            if (normalized == RoleModerator)
            {
                // Sees everything and can maintain content, but cannot delete or manage users.
                foreach (var module in Modules)
                {
                    result[module]["view"] = true;
                    result[module]["add"] = module != "users";
                    result[module]["edit"] = module != "users";
                }

                return result;
            }

            return result;
        }

        public static int CountGranted(Dictionary<string, Dictionary<string, bool>>? permissions)
        {
            var normalized = Normalize(permissions);
            return Modules.Sum(module => Actions.Count(action => normalized[module][action]));
        }

        /// <summary>
        /// The single check the rest of the site calls. An admin is allowed everything
        /// without consulting the grid, matching how the app treats the role.
        /// </summary>
        public static bool Allows(
            string? role,
            Dictionary<string, Dictionary<string, bool>>? permissions,
            string module,
            string action)
        {
            if (NormalizeRole(role) == RoleAdmin) return true;
            var normalized = Normalize(permissions);
            return normalized.TryGetValue(module, out var row)
                && row.TryGetValue(action, out var granted)
                && granted;
        }
    }
}
