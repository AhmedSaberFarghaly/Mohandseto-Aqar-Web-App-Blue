using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Mohandseto.Models;
using Mohandseto.Repository.AqarUserRepository;

namespace Mohandseto.Controllers
{
    public class ValidateController : Controller
    {
        private readonly UserManager<ApplicationIdentityUser> userManager;
        private readonly AqarUserRepository aqaruser;

        public ValidateController(UserManager<ApplicationIdentityUser> userManager,
                                  AqarUserRepository aqaruser)
        {
            this.userManager = userManager;
            this.aqaruser = aqaruser;
        }
        //public bool Applyoffer(int OfferNumber)
        //{
        //    string UserID = userManager.GetUserId(User);
        //    List<AqarUser> alloffers = aqaruser.GetAllAqarOffers(9);
        //    foreach (var item in alloffers)
        //    {
        //        if (UserID == item.UserId)
        //        {
        //            return false;
        //        }
        //    }
        //    return true;

        //}
        public IActionResult Applyoffer(int OfferNumber, int AqarNo)
        {
            string UserID = userManager.GetUserId(User);
            List<AqarUser> alloffers = aqaruser.GetAllAqarOffers(AqarNo);

            foreach (var item in alloffers)
            {
                if (UserID == item.UserId)
                {
                    return Json("You have already applied an offer for this product.");
                }
            }

            return Json(true); // User is eligible to apply the offer
        }
    }
}
