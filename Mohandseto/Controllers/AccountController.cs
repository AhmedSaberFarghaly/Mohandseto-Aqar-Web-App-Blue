using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Mohandseto.Models;
using Mohandseto.Repository.EmailServiceRepository;
using Mohandseto.Services;
using Mohandseto.ViewModel;
using System.Net;
using System.Threading.Tasks;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace Mohandseto.Controllers
{
    [EnableRateLimiting("forms")]
    public class AccountController : Controller
    {
        private readonly UserManager<ApplicationIdentityUser> usermanagr;
        private readonly SignInManager<ApplicationIdentityUser> signinmanager;
        private readonly RoleManager<IdentityRole> roleManager;
        private readonly IWebHostEnvironment webHostEnvironment;
        private readonly IConfiguration config;
        private readonly FirebaseCustomerAuthService firebaseAuth;
        private readonly ILogger<AccountController> logger;
        private readonly Context context;
        private readonly CrmCatalogService crmCatalogService;
        private readonly CrmContentMirror crmMirror;

        private readonly IEmailServiceRepository emailservices;

        public AccountController(UserManager<ApplicationIdentityUser> usermanagr,
                                 SignInManager<ApplicationIdentityUser> signinmanager,
                                  RoleManager<IdentityRole> _roleManager,
                                  IWebHostEnvironment _webHostEnvironment,
                                  IConfiguration config,
                                  FirebaseCustomerAuthService firebaseAuth,
                                  ILogger<AccountController> logger,
                                  IEmailServiceRepository emailservices,
                                  Context context,
                                  CrmCatalogService crmCatalogService,
                                  CrmContentMirror crmMirror
                                 )
        {
            this.usermanagr = usermanagr;
            this.signinmanager = signinmanager;
            roleManager = _roleManager;
            webHostEnvironment = _webHostEnvironment;
            this.config = config;
            this.firebaseAuth = firebaseAuth;
            this.logger = logger;
            this.emailservices = emailservices;
            this.context = context;
            this.crmCatalogService = crmCatalogService;
            this.crmMirror = crmMirror;
        }

        public IActionResult Register()
        {
            ViewData["Name"] = WebUtility.HtmlEncode(Request.Query["name"]);
            return View();
        }

        //**************************Register From DeeepSeek ***************

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RegisterAsync(RegisterViewModel UserData)
        {
            if (ModelState.IsValid)
            {
                UserData.Name = UserData.Name.Trim();
                UserData.Email = UserData.Email.Trim().ToLowerInvariant();
                UserData.Address = UserData.Address.Trim();
                UserData.Phone = UserData.Phone.Trim();

                var existingUserByEmail = await usermanagr.FindByEmailAsync(UserData.Email);

                if (existingUserByEmail != null)
                {
                    ModelState.AddModelError(nameof(UserData.Email), "البريد الإلكتروني مسجل بالفعل، يمكنك تسجيل الدخول مباشرة");
                    return View(UserData);
                }

                var UserDataFromRegisterForm = new ApplicationIdentityUser
                {
                    UserName = await CreateUniqueLocalUserNameAsync(UserData.Name),
                    Email = UserData.Email,
                    Address = UserData.Address,
                    PhoneNumber = UserData.Phone
                };

                IdentityResult result = await usermanagr.CreateAsync(UserDataFromRegisterForm, UserData.Password);
                if (result.Succeeded)
                {
                    var sharedRegistration = await firebaseAuth.RegisterAsync(
                        UserData.Email,
                        UserData.Password,
                        UserData.Name,
                        UserData.Phone,
                        UserData.Address);

                    if (!sharedRegistration.Succeeded || sharedRegistration.Customer is null)
                    {
                        var rollback = await usermanagr.DeleteAsync(UserDataFromRegisterForm);
                        if (!rollback.Succeeded)
                        {
                            logger.LogError(
                                "Could not roll back local user {UserId} after shared registration failed",
                                UserDataFromRegisterForm.Id);
                        }

                        AddSharedRegistrationError(sharedRegistration.Error);
                        return View(UserData);
                    }

                    await EnsureFirebaseLoginAsync(
                        UserDataFromRegisterForm,
                        sharedRegistration.Customer.Uid);
                    await signinmanager.SignInAsync(UserDataFromRegisterForm, false);

                    string subject = "New Account Created";
                    string body = $@"
                                    <h2>مرحبًا،</h2>
                                    <p>تم إنشاء حساب جديد بواسطة:</p>
                                    <ul>
                                        <li><strong>الاسم:</strong> {UserData.Name}</li>
                                        <li><strong>البريد الإلكتروني:</strong> {UserData.Email}</li>
                                    </ul>
                                    <p>مهندسيتو أحمد فرغلى</p>";

                    string toEmail = config["AdminNotifications:Email"] ?? string.Empty;
                    try
                    {
                        await emailservices.SendEmail(toEmail, subject, body);
                    }
                    catch (Exception ex)
                    {
                        // Account creation must not look unsuccessful just because the
                        // optional administrator notification is temporarily unavailable.
                        logger.LogWarning(
                            ex,
                            "The account was created but the administrator notification could not be sent");
                    }
                    return RedirectToAction("AqarSell", "Aqar");
                }
                else
                {
                    foreach (var error in result.Errors)
                    {
                        ModelState.AddModelError(string.Empty, error.Description);
                    }
                }
            }
            return View(UserData);
        }

        private async Task<string> CreateUniqueLocalUserNameAsync(
            string displayName,
            string? currentUserId = null)
        {
            var candidate = displayName;
            var suffix = 0;
            var existing = await usermanagr.FindByNameAsync(candidate);
            while (existing is not null && existing.Id != currentUserId)
            {
                suffix++;
                candidate = $"{displayName} {ToLetters(suffix)}";
                existing = await usermanagr.FindByNameAsync(candidate);
            }

            return candidate;
        }

        private async Task<string> SaveFile(IFormFile file, string folderPath)
        {
            if (file == null || file.Length == 0)
                return null;

            const long maxFileSize = 5 * 1024 * 1024;
            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
            var allowedContentTypes = new[] { "image/jpeg", "image/png", "image/gif", "image/webp" };
            var fileExtension = Path.GetExtension(file.FileName).ToLowerInvariant();

            if (file.Length > maxFileSize)
            {
                throw new ArgumentException("حجم الصورة يجب ألا يتجاوز 5 ميجابايت.");
            }

            if (!allowedExtensions.Contains(fileExtension) || !allowedContentTypes.Contains(file.ContentType))
            {
                throw new ArgumentException("يسمح برفع صور فقط بصيغة JPG أو PNG أو GIF أو WEBP.");
            }

            string uploadsFolder = Path.Combine(webHostEnvironment.WebRootPath, folderPath);
            if (!Directory.Exists(uploadsFolder))
            {
                Directory.CreateDirectory(uploadsFolder);
            }

            string uniqueFileName = $"{Guid.NewGuid():N}{fileExtension}";
            string filePath = Path.Combine(uploadsFolder, uniqueFileName);

            using (var fileStream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(fileStream);
            }

            return "/" + Path.Combine(folderPath, uniqueFileName).Replace("\\", "/");
        }

        private void DeleteFile(string filePath)
        {
            if (string.IsNullOrEmpty(filePath)) return;

            string fullPath = Path.Combine(webHostEnvironment.WebRootPath, filePath.TrimStart('/'));
            if (System.IO.File.Exists(fullPath))
            {
                System.IO.File.Delete(fullPath);
            }
        }

        //***************** Login************************************
        public IActionResult Login(bool suspended = false)
        {
            // Set by SharedAccountGuardFilter after it ends the session of an account the
            // CRM has suspended, so the user is told why rather than silently logged out.
            if (suspended)
            {
                ModelState.AddModelError("", "تم إيقاف هذا الحساب. تواصل مع الإدارة.");
            }

            return View();
        }

        [HttpGet]
        [Authorize]
        public async Task<IActionResult> Profile()
        {
            var user = await usermanagr.GetUserAsync(User);
            if (user is null)
            {
                return RedirectToAction(nameof(Login));
            }

            var roles = await usermanagr.GetRolesAsync(user);
            var role = roles.Contains("Admin")
                ? "مدير النظام"
                : roles.Contains("Moderator")
                    ? "مشرف"
                    : "مستخدم";

            return View(new ProfileViewModel
            {
                Name = user.UserName ?? "مستخدم",
                Email = user.Email ?? string.Empty,
                Phone = user.PhoneNumber ?? string.Empty,
                Address = user.Address ?? string.Empty,
                Role = role,
                CanAccessDashboard = roles.Contains("Admin") || roles.Contains("Moderator"),
                IsSharedWithMobile = await HasFirebaseLoginAsync(user)
            });
        }

        [HttpGet]
        [Authorize]
        public async Task<IActionResult> OpenDashboard()
        {
            var user = await usermanagr.GetUserAsync(User);
            if (user is null)
            {
                return Challenge();
            }

            var canAccessDashboard = await usermanagr.IsInRoleAsync(user, "Admin")
                || await usermanagr.IsInRoleAsync(user, "Moderator");
            if (!canAccessDashboard)
            {
                return Forbid();
            }

            // Refresh stale cookies so roles synchronized from Firebase are
            // included before the Dashboard authorization check runs.
            await signinmanager.RefreshSignInAsync(user);
            return RedirectToAction("Index", "Dashboard");
        }

        [HttpGet]
        [Authorize]
        public async Task<IActionResult> Favorites()
        {
            var user = await usermanagr.GetUserAsync(User);
            if (user is null)
            {
                return Challenge();
            }

            var savedFavorites = await context.FavoriteProperties
                .AsNoTracking()
                .Where(item => item.UserId == user.Id)
                .OrderByDescending(item => item.CreatedAt)
                .ToListAsync();

            var propertiesByKey = new Dictionary<string, Aqar>(StringComparer.OrdinalIgnoreCase);
            var catalogIds = savedFavorites
                .Where(item => item.PropertyKey.StartsWith("catalog:", StringComparison.OrdinalIgnoreCase))
                .Select(item => item.PropertyKey["catalog:".Length..])
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            if (catalogIds.Count > 0)
            {
                var catalog = await crmCatalogService.GetCatalogAsync(HttpContext.RequestAborted);
                if (catalog is not null)
                {
                    foreach (var property in catalog.ToAqars()
                                 .Where(item => !string.IsNullOrWhiteSpace(item.CatalogId)
                                     && catalogIds.Contains(item.CatalogId)))
                    {
                        propertiesByKey[$"catalog:{property.CatalogId}"] = property;
                    }
                }
            }

            var localIds = savedFavorites
                .Where(item => item.PropertyKey.StartsWith("local:", StringComparison.OrdinalIgnoreCase))
                .Select(item => int.TryParse(item.PropertyKey["local:".Length..], out var id) ? id : 0)
                .Where(id => id > 0)
                .Distinct()
                .ToList();

            if (localIds.Count > 0)
            {
                var localProperties = await context.Aqars
                    .AsNoTracking()
                    .Include(item => item.offerType)
                    .Include(item => item.TypesOfAqar)
                    .Where(item => localIds.Contains(item.Id) && !item.SoftDelete)
                    .ToListAsync();

                foreach (var property in localProperties)
                {
                    propertiesByKey[$"local:{property.Id}"] = property;
                }
            }

            var properties = savedFavorites
                .Where(item => propertiesByKey.ContainsKey(item.PropertyKey))
                .Select(item => propertiesByKey[item.PropertyKey])
                .ToList();

            ViewBag.FavoriteCount = savedFavorites.Count;
            return View(properties);
        }

        [HttpGet]
        [Authorize]
        public async Task<IActionResult> FavoriteKeys()
        {
            var user = await usermanagr.GetUserAsync(User);
            if (user is null)
            {
                return Unauthorized();
            }

            var keys = await context.FavoriteProperties
                .AsNoTracking()
                .Where(item => item.UserId == user.Id)
                .OrderByDescending(item => item.CreatedAt)
                .Select(item => item.PropertyKey)
                .ToListAsync();

            return Json(new { keys, count = keys.Count });
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleFavorite([FromBody] FavoriteToggleRequest request)
        {
            var user = await usermanagr.GetUserAsync(User);
            if (user is null)
            {
                return Unauthorized();
            }

            var propertyKey = NormalizeFavoriteKey(request.PropertyKey);
            if (propertyKey is null)
            {
                return BadRequest(new { message = "معرّف العقار غير صالح." });
            }

            var existing = await context.FavoriteProperties
                .FirstOrDefaultAsync(item => item.UserId == user.Id && item.PropertyKey == propertyKey);
            var isFavorite = existing is null;

            if (existing is null)
            {
                context.FavoriteProperties.Add(new FavoriteProperty
                {
                    UserId = user.Id,
                    PropertyKey = propertyKey
                });
            }
            else
            {
                context.FavoriteProperties.Remove(existing);
            }

            await context.SaveChangesAsync();
            var count = await context.FavoriteProperties.CountAsync(item => item.UserId == user.Id);
            await MirrorFavoriteAsync(user, propertyKey, isFavorite);
            return Json(new { propertyKey, isFavorite, count });
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SyncFavorites([FromBody] FavoriteSyncRequest request)
        {
            var user = await usermanagr.GetUserAsync(User);
            if (user is null)
            {
                return Unauthorized();
            }

            var requestedKeys = (request.PropertyKeys ?? new List<string>())
                .Select(NormalizeFavoriteKey)
                .Where(key => key is not null)
                .Select(key => key!)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Take(200)
                .ToList();

            var existingKeys = await context.FavoriteProperties
                .Where(item => item.UserId == user.Id)
                .Select(item => item.PropertyKey)
                .ToListAsync();
            var existingSet = existingKeys.ToHashSet(StringComparer.OrdinalIgnoreCase);

            var newKeys = requestedKeys.Where(key => !existingSet.Contains(key)).ToList();
            foreach (var key in newKeys)
            {
                context.FavoriteProperties.Add(new FavoriteProperty
                {
                    UserId = user.Id,
                    PropertyKey = key
                });
            }

            await context.SaveChangesAsync();
            foreach (var key in newKeys)
            {
                await MirrorFavoriteAsync(user, key, true);
            }
            var keys = await context.FavoriteProperties
                .AsNoTracking()
                .Where(item => item.UserId == user.Id)
                .OrderByDescending(item => item.CreatedAt)
                .Select(item => item.PropertyKey)
                .ToListAsync();

            return Json(new { keys, count = keys.Count });
        }

        /// <summary>
        /// Only "catalog:{id}" keys carry a real Firestore property id — "local:{id}"
        /// refers to a row that only exists in this site's own SQL table (no confirmed
        /// Firestore counterpart id to write against), so those are deliberately left
        /// local-only rather than risk mirroring a favorite against the wrong document.
        /// </summary>
        private async Task MirrorFavoriteAsync(ApplicationIdentityUser user, string propertyKey, bool isFavorite)
        {
            if (!propertyKey.StartsWith("catalog:", StringComparison.OrdinalIgnoreCase)) return;
            var propertyId = propertyKey["catalog:".Length..];
            if (string.IsNullOrWhiteSpace(propertyId)) return;

            await crmCatalogService.SetFavoriteAsync(new CrmFavoriteSubmission
            {
                UserId = user.Id,
                UserName = user.UserName ?? user.Email ?? string.Empty,
                UserPhone = user.PhoneNumber ?? string.Empty,
                UserEmail = user.Email ?? string.Empty,
                PropertyId = propertyId,
                IsFavorite = isFavorite
            }, HttpContext.RequestAborted);
        }

        private static string? NormalizeFavoriteKey(string? propertyKey)
        {
            var key = propertyKey?.Trim();
            if (string.IsNullOrWhiteSpace(key) || key.Length > 200)
            {
                return null;
            }

            if (key.StartsWith("catalog:", StringComparison.OrdinalIgnoreCase))
            {
                var id = key["catalog:".Length..].Trim();
                return string.IsNullOrWhiteSpace(id) ? null : $"catalog:{id}";
            }

            if (key.StartsWith("local:", StringComparison.OrdinalIgnoreCase)
                && int.TryParse(key["local:".Length..], out var localId)
                && localId > 0)
            {
                return $"local:{localId}";
            }

            return null;
        }

        public sealed class FavoriteToggleRequest
        {
            public string? PropertyKey { get; set; }
        }

        public sealed class FavoriteSyncRequest
        {
            public List<string>? PropertyKeys { get; set; }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(loginViewModel model)
        {
            if (ModelState.IsValid)
            {
                model.Username = model.Username.Trim();

                // Shared accounts use Firebase as the password authority. A mobile
                // account is mirrored locally only to issue the website's secure cookie.
                if (model.Username.Contains('@'))
                {
                    if (!firebaseAuth.IsConfigured)
                    {
                        ModelState.AddModelError(
                            "",
                            "خدمة حسابات التطبيق غير مهيأة على الويب حاليًا. حاول مرة أخرى بعد قليل.");
                        return View(model);
                    }

                    var sharedLogin = await firebaseAuth.LoginAsync(
                        model.Username,
                        model.Password);

                    if (sharedLogin.Succeeded && sharedLogin.Customer is not null)
                    {
                        if (!sharedLogin.Customer.IsActive ||
                            sharedLogin.Customer.IsPhoneBlocked)
                        {
                            ModelState.AddModelError("", "هذا الحساب موقوف حاليًا.");
                            return View(model);
                        }

                        var sharedUser = await FindOrCreateLocalUserAsync(sharedLogin.Customer);
                        if (sharedUser is null)
                        {
                            ModelState.AddModelError(
                                "",
                                "تم التحقق من الحساب، لكن تعذر إنشاء جلسة الويب. حاول مرة أخرى.");
                            return View(model);
                        }

                        await EnsureFirebaseLoginAsync(sharedUser, sharedLogin.Customer.Uid);
                        await signinmanager.SignInAsync(sharedUser, model.RememberMe);
                        return RedirectToAction("AqarSell", "Aqar");
                    }

                    if (sharedLogin.Error == FirebaseAuthError.Disabled)
                    {
                        ModelState.AddModelError("", "هذا الحساب موقوف حاليًا.");
                        return View(model);
                    }

                    if (sharedLogin.Error == FirebaseAuthError.Unavailable ||
                        sharedLogin.Error == FirebaseAuthError.NotConfigured)
                    {
                        ModelState.AddModelError(
                            "",
                            "تعذر الاتصال بخدمة حسابات التطبيق الآن. حاول مرة أخرى بعد قليل.");
                        return View(model);
                    }

                    var possibleLinkedUser = await usermanagr.FindByEmailAsync(model.Username);
                    if (possibleLinkedUser is not null &&
                        await HasFirebaseLoginAsync(possibleLinkedUser))
                    {
                        ModelState.AddModelError("", "البريد الإلكتروني أو كلمة المرور غير صحيحة");
                        return View(model);
                    }
                }

                // Try finding user by email
                var user = await usermanagr.FindByEmailAsync(model.Username);

                // If not found, try by phone number
                if (user == null && !string.IsNullOrEmpty(model.Username))
                {
                    user = await usermanagr.Users.FirstOrDefaultAsync(u => u.PhoneNumber == model.Username);
                }

                // If still not found, try by username
                if (user == null)
                {
                    user = await usermanagr.FindByNameAsync(model.Username);
                }

                // Check password if user was found
                if (user != null)
                {
                    var result = await signinmanager.CheckPasswordSignInAsync(user, model.Password, false);

                    if (result.Succeeded)
                    {
                        await TryMigrateLegacyUserToFirebaseAsync(user, model.Password);
                        await signinmanager.SignInAsync(user, model.RememberMe);
                        return RedirectToAction("AqarSell", "Aqar");
                    }

                    if (result.IsLockedOut)
                    {
                        ModelState.AddModelError("", "حسابك موقوف مؤقتًا.");
                        return View(model);
                    }

                    if (result.RequiresTwoFactor)
                    {
                        return RedirectToAction("LoginWith2fa", new { ReturnUrl = Url.Action("AqarSell"), RememberMe = model.RememberMe });
                    }
                }

                // General error if no match is found
                ModelState.AddModelError("", "رقم الهاتف أو البريد الإلكتروني غير صحيح");
                return View(model);
            }

            return View(model);
        }

        [HttpGet]
        public IActionResult ForgotPassword()
        {
            return View();
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
        {
            if (ModelState.IsValid)
            {
                // Firebase sends the reset message for accounts originating from either
                // client, so changing the password remains valid on mobile and web.
                if (await firebaseAuth.SendPasswordResetEmailAsync(model.Email))
                {
                    return RedirectToAction("ForgotPasswordConfirmation");
                }

                var user = await usermanagr.FindByEmailAsync(model.Email);
                if (user == null)
                {
                    // Don't reveal that the user does not exist or is not confirmed
                    return RedirectToAction("ForgotPasswordConfirmation");
                }

                var token = await usermanagr.GeneratePasswordResetTokenAsync(user);
                var callbackUrl = Url.Action(
                    "ResetPassword",
                    "Account",
                    new { userId = user.Id, email = user.Email ,token = token },
                    protocol: Request.Scheme);

                await emailservices.SendEmail(
                    user.Email,
                    "Reset Your Password",
                    $@"
                       <div style=""font-family: Arial, sans-serif; max-width: 600px; margin: auto; padding: 20px; border: 1px solid #eaeaea; border-radius: 10px;"">
                            <h2 style=""color: #2c3e50;"">Reset Your Password</h2>
    
                            <p>Hello,</p>

                            <p>We received a request to reset the password for your account at <strong>مهندسيتو عقار</strong>.</p>

                            <p>If you made this request, please click the button below to reset your password:</p>

                            <div style=""text-align: center; margin: 30px 0;"">
                                <a href=""{callbackUrl}"" 
                                   style=""background-color: #007BFF; color: white; padding: 14px 28px; text-decoration: none; border-radius: 5px; display: inline-block;"">
                                   Reset Password
                                </a>
                            </div>

                            <p>If you did not request a password reset, please ignore this email or contact our support team immediately.</p>

                            <p>Thank you,<br><strong>Mohandseto Aqar Team</strong></p>

                            <hr style=""margin-top: 30px; margin-bottom: 20px;"" />

                            <p style=""font-size: 0.9em; color: #888;"">
                                This link will expire in 24 hours for security reasons. If you're having trouble clicking the button above, copy and paste the following URL into your browser:
                                <br />
                                //<a href=""{callbackUrl}"" style=""word-break: break-all;"">{callbackUrl}</a>
                            </p>
                        </div>
                     " 
                );

                return RedirectToAction("ForgotPasswordConfirmation");
            }

            return View(model);
        }

        private async Task<ApplicationIdentityUser?> FindOrCreateLocalUserAsync(
            FirebaseCustomer customer)
        {
            var user = await usermanagr.FindByLoginAsync(
                FirebaseCustomerAuthService.LoginProvider,
                customer.Uid);
            user ??= await usermanagr.FindByEmailAsync(customer.Email);

            if (user is not null)
            {
                var changed = false;
                if (!string.IsNullOrWhiteSpace(customer.Name))
                {
                    var syncedUserName = await CreateUniqueLocalUserNameAsync(
                        customer.Name.Trim(),
                        user.Id);
                    if (!string.Equals(user.UserName, syncedUserName, StringComparison.Ordinal))
                    {
                        user.UserName = syncedUserName;
                        changed = true;
                    }
                }
                if (!string.IsNullOrWhiteSpace(customer.Phone) &&
                    !string.Equals(user.PhoneNumber, customer.Phone, StringComparison.Ordinal))
                {
                    user.PhoneNumber = customer.Phone;
                    changed = true;
                }
                if (!string.IsNullOrWhiteSpace(customer.Address) &&
                    !string.Equals(user.Address, customer.Address, StringComparison.Ordinal))
                {
                    user.Address = customer.Address;
                    changed = true;
                }
                // Firestore is the authority for a shared account's grants. Mirroring them
                // here on every sign-in means the per-request check is a local column read
                // instead of a call to Firestore, while the CRM stays the only place they
                // are edited.
                var syncedPermissions = AppPermissions.Serialize(
                    customer.Permissions ?? AppPermissions.Empty());
                if (!string.Equals(user.PermissionsJson, syncedPermissions, StringComparison.Ordinal))
                {
                    user.PermissionsJson = syncedPermissions;
                    changed = true;
                }

                if (changed)
                {
                    await usermanagr.UpdateAsync(user);
                }
                await SyncFirebaseRoleAsync(user, customer.Role);
                return user;
            }

            user = new ApplicationIdentityUser
            {
                UserName = !string.IsNullOrWhiteSpace(customer.Name)
                    ? await CreateUniqueLocalUserNameAsync(customer.Name.Trim())
                    : await CreateUniqueUserNameAsync(customer),
                Email = customer.Email,
                PhoneNumber = customer.Phone ?? string.Empty,
                Address = customer.Address ?? string.Empty,
                PermissionsJson = AppPermissions.Serialize(
                    customer.Permissions ?? AppPermissions.Empty())
            };

            var created = await usermanagr.CreateAsync(user);
            if (created.Succeeded)
            {
                await SyncFirebaseRoleAsync(user, customer.Role);
                return user;
            }

            logger.LogError(
                "Could not mirror Firebase user {Uid} locally: {Errors}",
                customer.Uid,
                string.Join("; ", created.Errors.Select(error => error.Description)));
            return null;
        }

        private async Task SyncFirebaseRoleAsync(
            ApplicationIdentityUser user,
            string firebaseRole)
        {
            var localRole = firebaseRole.Trim().ToLowerInvariant() switch
            {
                "admin" or "administrator" or "superadmin" or "super_admin" => "Admin",
                "moderator" => "Moderator",
                _ => null
            };

            if (localRole is null || await usermanagr.IsInRoleAsync(user, localRole))
            {
                return;
            }

            if (!await roleManager.RoleExistsAsync(localRole))
            {
                var roleResult = await roleManager.CreateAsync(new IdentityRole(localRole));
                if (!roleResult.Succeeded)
                {
                    logger.LogError(
                        "Could not create local role {Role}: {Errors}",
                        localRole,
                        string.Join("; ", roleResult.Errors.Select(error => error.Description)));
                    return;
                }
            }

            var result = await usermanagr.AddToRoleAsync(user, localRole);
            if (!result.Succeeded)
            {
                logger.LogError(
                    "Could not sync Firebase role {Role} for user {UserId}: {Errors}",
                    localRole,
                    user.Id,
                    string.Join("; ", result.Errors.Select(error => error.Description)));
            }
        }

        private async Task<string> CreateUniqueUserNameAsync(FirebaseCustomer customer)
        {
            var emailPrefix = customer.Email.Split('@', 2)[0];
            var letters = new string(emailPrefix
                .Where(character => character is >= 'A' and <= 'Z' or >= 'a' and <= 'z')
                .ToArray());
            if (letters.Length < 2)
            {
                letters = "Customer";
            }

            var uidSuffix = new string(customer.Uid
                .Take(10)
                .Select(character => (char)('a' + (character % 26)))
                .ToArray());
            var candidate = $"{letters} {uidSuffix}";
            var counter = 0;
            while (await usermanagr.FindByNameAsync(candidate) is not null)
            {
                counter++;
                candidate = $"{letters} {uidSuffix}{ToLetters(counter)}";
            }
            return candidate;
        }

        private static string ToLetters(int value)
        {
            var result = string.Empty;
            do
            {
                result = (char)('a' + (value % 26)) + result;
                value /= 26;
            } while (value > 0);
            return result;
        }

        private async Task EnsureFirebaseLoginAsync(
            ApplicationIdentityUser user,
            string firebaseUid)
        {
            var owner = await usermanagr.FindByLoginAsync(
                FirebaseCustomerAuthService.LoginProvider,
                firebaseUid);
            if (owner is not null)
            {
                return;
            }

            var logins = await usermanagr.GetLoginsAsync(user);
            if (logins.Any(login =>
                login.LoginProvider == FirebaseCustomerAuthService.LoginProvider))
            {
                return;
            }

            var result = await usermanagr.AddLoginAsync(
                user,
                new UserLoginInfo(
                    FirebaseCustomerAuthService.LoginProvider,
                    firebaseUid,
                    "حساب التطبيق"));
            if (!result.Succeeded)
            {
                logger.LogWarning(
                    "Could not link local user {UserId} to Firebase uid {Uid}: {Errors}",
                    user.Id,
                    firebaseUid,
                    string.Join("; ", result.Errors.Select(error => error.Description)));
            }
        }

        private async Task<bool> HasFirebaseLoginAsync(ApplicationIdentityUser user)
        {
            var logins = await usermanagr.GetLoginsAsync(user);
            return logins.Any(login =>
                login.LoginProvider == FirebaseCustomerAuthService.LoginProvider);
        }

        private async Task TryMigrateLegacyUserToFirebaseAsync(
            ApplicationIdentityUser user,
            string password)
        {
            if (!firebaseAuth.IsConfigured ||
                string.IsNullOrWhiteSpace(user.Email) ||
                await HasFirebaseLoginAsync(user))
            {
                return;
            }

            // An existing mobile identity may already have the same email. First try
            // linking it with the supplied password; otherwise create it for this
            // legacy website account.
            var shared = await firebaseAuth.LoginAsync(user.Email, password);
            if (!shared.Succeeded &&
                shared.Error == FirebaseAuthError.InvalidCredentials)
            {
                shared = await firebaseAuth.RegisterAsync(
                    user.Email,
                    password,
                    user.UserName ?? "Customer",
                    user.PhoneNumber ?? string.Empty,
                    user.Address ?? string.Empty);
            }

            if (shared.Succeeded && shared.Customer is not null)
            {
                await EnsureFirebaseLoginAsync(user, shared.Customer.Uid);
            }
            else
            {
                logger.LogWarning(
                    "Legacy user {UserId} signed in locally but could not be linked to Firebase ({Error})",
                    user.Id,
                    shared.Error);
            }
        }

        private void AddSharedRegistrationError(FirebaseAuthError error)
        {
            var message = error switch
            {
                FirebaseAuthError.EmailExists =>
                    "البريد الإلكتروني مسجل بالفعل في التطبيق. سجّل الدخول به بدل إنشاء حساب جديد.",
                FirebaseAuthError.WeakPassword =>
                    "كلمة المرور غير مقبولة. استخدم 6 أحرف وأرقام على الأقل.",
                FirebaseAuthError.NotConfigured =>
                    "ربط حسابات التطبيق غير مُهيأ حاليًا. تواصل مع مسؤول النظام.",
                FirebaseAuthError.ProfileWriteFailed =>
                    "تعذر حفظ ملف الحساب المشترك. حاول مرة أخرى بعد قليل.",
                _ =>
                    "تعذر إنشاء الحساب المشترك مع التطبيق الآن. حاول مرة أخرى بعد قليل."
            };
            ModelState.AddModelError(string.Empty, message);
        }
        [HttpGet]
        public IActionResult ForgotPasswordConfirmation()
        {
            return View();
        }

        [HttpGet]
        public IActionResult ResetPassword(string token, string email)
        {
            if (token == null || email == null)
            {
                ModelState.AddModelError(string.Empty, "Invalid password reset token.");
            }
            return View(new ResetPasswordViewModel { Token = token, Email = email });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPasswordAction(ResetPasswordViewModel model)
        {
            if (ModelState.IsValid)
            {
                var user = await usermanagr.FindByEmailAsync(model.Email);
                if (user == null)
                {
                    return RedirectToAction("ResetPasswordConfirmation");
                }

                var result = await usermanagr.ResetPasswordAsync(user, model.Token, model.Password);
                if (result.Succeeded)
                {
                    await signinmanager.SignInAsync(user, false);
                    return RedirectToAction("Aqarsell","Aqar");
                }

                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
            }

            return View("ResetPassword",model);
        }

        //************************ Logout***********************
        public async Task<IActionResult> Logout()
        {
            await signinmanager.SignOutAsync();
            return RedirectToAction("Login");
        }

        //************************************** Add Role **********************
        public IActionResult AddRole()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = ("Admin"))]
        public async Task<IActionResult> AddRole(AddRoleViewModel RoleName)
        {
            if (ModelState.IsValid == true)
            {
                IdentityRole role = new IdentityRole() { Name = RoleName.Name };
                IdentityResult result = await roleManager.CreateAsync(role);
                if (result.Succeeded)
                {
                    return RedirectToAction("Index", "Dashboard");
                }
                else
                {
                    foreach (var item in result.Errors)
                    {
                        ModelState.AddModelError("", item.Description);
                    }
                }
            }
            return View(RoleName);
        }

        [Authorize(Roles = ("Admin"))]
        public IActionResult AddAdmin()
        {
            var Roles = roleManager.Roles.ToList();
            ViewData["Roles"] = Roles;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = ("Admin"))]
        public async Task<IActionResult> AddAdminAsync(RegisterViewModel AdminData, string RoleName)
        {
            if (string.IsNullOrEmpty(RoleName))
            {
                ModelState.AddModelError("", "Please select a valid role.");
                return View(AdminData);
            }
            var roleExists = await roleManager.RoleExistsAsync(RoleName);
            if (!roleExists)
            {
                ModelState.AddModelError("", "Selected role does not exist.");
                return View(AdminData);
            }

            if (ModelState.IsValid == true)
            {
                var UserDataFromRegisterForm = new ApplicationIdentityUser();
                UserDataFromRegisterForm.UserName = AdminData.Name;
                UserDataFromRegisterForm.PasswordHash = AdminData.Password;
                UserDataFromRegisterForm.Email = AdminData.Email;
                UserDataFromRegisterForm.Address = AdminData.Address;
                UserDataFromRegisterForm.PhoneNumber = AdminData.Phone;

                var rawPassword = UserDataFromRegisterForm.PasswordHash;
                IdentityResult result = await usermanagr.CreateAsync(UserDataFromRegisterForm, rawPassword);
                if (result.Succeeded)
                {
                    await usermanagr.AddToRoleAsync(UserDataFromRegisterForm, RoleName);

                    // Only Admin and Moderator have a meaning outside this website; a
                    // custom role created via AddRole stays local, same as in the CRM.
                    var appRole = RoleName switch { "Admin" => "admin", "Moderator" => "moderator", _ => null };
                    if (appRole is not null && firebaseAuth.IsConfigured && crmMirror.IsConfigured)
                    {
                        // Two steps, deliberately: this account registers itself (fine —
                        // that grants nothing), then the CRM elevates it using a
                        // credential this website does not hold. A freshly signed-up
                        // account cannot write "admin" onto itself directly; Firestore's
                        // rules correctly refuse that as self-escalation.
                        var created = await firebaseAuth.CreateAccountOnlyAsync(
                            UserDataFromRegisterForm.Email, rawPassword);

                        if (created.Succeeded && created.Uid is not null)
                        {
                            var provisioned = await crmMirror.ProvisionStaffAsync(
                                created.Uid, appRole,
                                UserDataFromRegisterForm.UserName,
                                UserDataFromRegisterForm.PhoneNumber ?? string.Empty,
                                UserDataFromRegisterForm.Email);

                            if (provisioned.Succeeded)
                            {
                                await usermanagr.AddLoginAsync(
                                    UserDataFromRegisterForm,
                                    new UserLoginInfo(FirebaseCustomerAuthService.LoginProvider, created.Uid, "Firebase"));
                                // So this session's own permission checks reflect the
                                // grant immediately, without waiting on the next
                                // background refresh.
                                UserDataFromRegisterForm.PermissionsJson =
                                    AppPermissions.Serialize(AppPermissions.ForRole(appRole));
                                await usermanagr.UpdateAsync(UserDataFromRegisterForm);
                            }
                            else
                            {
                                TempData["CrmMirrorWarning"] =
                                    "تم إنشاء الحساب محليًا على الويب فقط. تعذّر ربطه بالتطبيق والـ CRM؛ لن يستطيع الدخول إلا من هنا حتى تتم إعادة المحاولة.";
                            }
                        }
                        else if (created.Error == FirebaseAuthError.EmailExists)
                        {
                            // This email already has a shared account; use the app's
                            // permissions screen for it instead of creating a duplicate.
                            TempData["CrmMirrorWarning"] =
                                "تم إنشاء الحساب محليًا. هذا البريد له حساب مشترك بالفعل — استخدم شاشة صلاحيات مستخدمي التطبيق لمنحه صلاحيات الإدارة بدلاً من هذه الشاشة.";
                        }
                        else
                        {
                            TempData["CrmMirrorWarning"] =
                                "تم إنشاء الحساب محليًا على الويب فقط. تعذّر ربطه بالتطبيق والـ CRM؛ لن يستطيع الدخول إلا من هنا حتى تتم إعادة المحاولة.";
                        }
                    }

                    await signinmanager.SignInAsync(UserDataFromRegisterForm, false);

                    return RedirectToAction("Index", "Home");
                }
            }
            ModelState.AddModelError("", "Error");
            return View(AdminData);
        }
    }
}
