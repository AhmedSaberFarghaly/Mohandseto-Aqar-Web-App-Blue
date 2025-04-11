using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Mohandseto.Models;
using Mohandseto.ViewModel;
using System.Threading.Tasks;

namespace Mohandseto.Controllers
{
    
    public class AccountController : Controller
    {
        private readonly UserManager<ApplicationIdentityUser> usermanagr;
        private readonly SignInManager<ApplicationIdentityUser> signinmanager;
        private readonly RoleManager<IdentityRole> roleManager;
        private readonly IWebHostEnvironment webHostEnvironment;

        public AccountController(UserManager<ApplicationIdentityUser> usermanagr,
                                 SignInManager<ApplicationIdentityUser> signinmanager,
                                 RoleManager<IdentityRole> _roleManager,
                                 IWebHostEnvironment _webHostEnvironment
                                )
        {
            this.usermanagr = usermanagr;
            this.signinmanager = signinmanager;
            roleManager = _roleManager;
            webHostEnvironment = _webHostEnvironment;
        }

        public IActionResult Register()
        {
            return View();
        }

        //**************************Register From DeeepSeek ***************

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RegisterAsync(RegisterViewModel UserData)
        {
            if (ModelState.IsValid)
            {
                // Handle file uploads
                string frontImagePath = await SaveFile(UserData.FrontId, "photos/NID");
                string backImagePath = await SaveFile(UserData.BackId, "photos/NID");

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
                    return RedirectToAction("AqarSell", "Aqar");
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

            string uploadsFolder = Path.Combine(webHostEnvironment.WebRootPath, folderPath);

            if (!Directory.Exists(uploadsFolder))
            {
                Directory.CreateDirectory(uploadsFolder);
            }

            string uniqueFileName = Guid.NewGuid().ToString() + "_" + Path.GetFileName(file.FileName);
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
        public async Task<IActionResult> LoginAsync(loginViewModel UserLoginData)
        {
            if (ModelState.IsValid == true)
            {
                ApplicationIdentityUser data = await usermanagr.FindByNameAsync(UserLoginData.Username);
                if (data != null)
                {
                    bool result = await usermanagr.CheckPasswordAsync(data, UserLoginData.Password);
                    if (result != null)
                    {
                        await signinmanager.SignInAsync(data, UserLoginData.Ispresisted);
                        return RedirectToAction("AqarSell", "Aqar");
                    }
                }
            }
            ModelState.AddModelError("", "UserName Or Password Invalid");
            return View(UserLoginData);
        }

        //************************ Logout***********************
        public async Task<IActionResult> Logout()
        {
            await signinmanager.SignOutAsync();
            return RedirectToAction("Login");
        }

        //************************************** Add Role **********************
        public  IActionResult AddRole()
        {
            return View();
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = ("Admin"))]
        public async Task<IActionResult> AddRole(AddRoleViewModel RoleName)
        {
           if(ModelState.IsValid==true)
            {
                IdentityRole role = new IdentityRole() { Name = RoleName.Name };
               IdentityResult result=await roleManager.CreateAsync(role);
                if (result.Succeeded)
                {
                    return RedirectToAction("Index","Dashboard");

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
        public async Task<IActionResult> AddAdminAsync(RegisterViewModel AdminData,string RoleName)
        {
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