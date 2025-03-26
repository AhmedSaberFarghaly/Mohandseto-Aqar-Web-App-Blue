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

        public AccountController(UserManager<ApplicationIdentityUser> usermanagr,
                                 SignInManager<ApplicationIdentityUser> signinmanager)
        {
            this.usermanagr = usermanagr;
            this.signinmanager = signinmanager;
        }

        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RegisterAsync(RegisterViewModel UserData)
        {
            if (ModelState.IsValid == true)
            {
                var UserDataFromRegisterForm = new ApplicationIdentityUser();
                UserDataFromRegisterForm.UserName = UserData.Name;
                UserDataFromRegisterForm.PasswordHash = UserData.Password;
                UserDataFromRegisterForm.Email = UserData.Email;
                UserDataFromRegisterForm.Address = UserData.Address;
                UserDataFromRegisterForm.PhoneNumber = UserData.Phone;
                UserDataFromRegisterForm.FrontND = UserData.FrontId;
                UserDataFromRegisterForm.BackND = UserData.BackId;

                IdentityResult result = await usermanagr.CreateAsync(UserDataFromRegisterForm, UserDataFromRegisterForm.PasswordHash);
                if (result.Succeeded)
                {
                    await signinmanager.SignInAsync(UserDataFromRegisterForm, false);
                    return RedirectToAction("AqarSell", "Aqar");
                }
            }
            ModelState.AddModelError("", "Error");
            return View(UserData);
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
    }
}