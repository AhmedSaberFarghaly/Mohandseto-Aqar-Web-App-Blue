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

        private readonly IEmailServiceRepository emailservices;

        public AccountController(UserManager<ApplicationIdentityUser> usermanagr,
                                 SignInManager<ApplicationIdentityUser> signinmanager,
                                  RoleManager<IdentityRole> _roleManager,
                                  IWebHostEnvironment _webHostEnvironment,
                                  IConfiguration config,
                               
                                  IEmailServiceRepository emailservices
                                 )
        {
            this.usermanagr = usermanagr;
            this.signinmanager = signinmanager;
            roleManager = _roleManager;
            webHostEnvironment = _webHostEnvironment;
            this.config = config;
            this.emailservices = emailservices;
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
                // Check for existing users
                var existingUserByName = await usermanagr.FindByNameAsync(UserData.Name);
                var existingUserByEmail = await usermanagr.FindByEmailAsync(UserData.Email);
                var existingUserByPhone = await usermanagr.Users.FirstOrDefaultAsync(u => u.PhoneNumber == UserData.Phone);

                if (existingUserByName != null)
                {
                    ModelState.AddModelError(nameof(UserData.Name), " اسم المستخدم غير متاح برجاء ادخال اسم مستخدم اخر");
                    return View(UserData);
                }

                if (existingUserByEmail != null)
                {
                    ModelState.AddModelError(nameof(UserData.Email), "البريد الإلكتروني مسجل بالفعل برجاء ادخال رقم أخر");
                    return View(UserData);
                }

                if (existingUserByPhone != null)
                {
                    ModelState.AddModelError(nameof(UserData.Phone), "رقم الهاتف مسجل بالفعل برجاء ادخال رقم أخر");
                    return View(UserData);
                }

                string frontImagePath;
                string backImagePath;
                try
                {
                    frontImagePath = await SaveFile(UserData.FrontId, "photos/NID");
                    backImagePath = await SaveFile(UserData.BackId, "photos/NID");
                }
                catch (ArgumentException ex)
                {
                    ModelState.AddModelError(string.Empty, ex.Message);
                    return View(UserData);
                }

                var UserDataFromRegisterForm = new ApplicationIdentityUser
                {
                    UserName = UserData.Name,
                    PasswordHash = UserData.Password,
                    Email = UserData.Email,
                    Address = UserData.Address,
                    PhoneNumber = UserData.Phone,
                    FrontND = frontImagePath,
                    BackND = backImagePath
                };

                IdentityResult result = await usermanagr.CreateAsync(UserDataFromRegisterForm, UserData.Password);
                if (result.Succeeded)
                {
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
                    await emailservices.SendEmail(toEmail, subject, body);
                    return RedirectToAction("login");
                }
                else
                {
                    // Clean up uploaded files if user creation failed
                    if (frontImagePath != null) DeleteFile(frontImagePath);
                    if (backImagePath != null) DeleteFile(backImagePath);

                    foreach (var error in result.Errors)
                    {
                        ModelState.AddModelError(string.Empty, error.Description);
                    }
                }
            }
            return View(UserData);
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
        public IActionResult Login()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(loginViewModel model)
        {
            if (ModelState.IsValid)
            {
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
                        await signinmanager.SignInAsync(user, false);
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
                //UserDataFromRegisterForm.FrontND = AdminData.FrontId;
                //UserDataFromRegisterForm.BackND = AdminData.BackId;

                IdentityResult result = await usermanagr.CreateAsync(UserDataFromRegisterForm, UserDataFromRegisterForm.PasswordHash);
                if (result.Succeeded)
                {
                    await usermanagr.AddToRoleAsync(UserDataFromRegisterForm, RoleName);
                    await signinmanager.SignInAsync(UserDataFromRegisterForm, false);

                    return RedirectToAction("Index", "Home");
                }
            }
            ModelState.AddModelError("", "Error");
            return View(AdminData);
        }
    }
}
