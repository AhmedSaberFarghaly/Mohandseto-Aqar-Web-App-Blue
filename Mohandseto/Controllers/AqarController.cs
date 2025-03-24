using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Mohandseto.Models;
using Mohandseto.Repository.AqarRepository;
using Mohandseto.Repository.AqarUserRepository;
using Mohandseto.ViewModel;

namespace Mohandseto.Controllers
{
    public class AqarController : Controller
    {
        private readonly IAqarRepository aqar;
        private readonly UserManager<ApplicationIdentityUser> userManager;
        private readonly IAqarUserRepository aqarUser;
        public AqarController(IAqarRepository aqar,
                              UserManager<ApplicationIdentityUser> userManager,
                              IAqarUserRepository AqarUser)
        {
            //this.context = context;
            this.aqar = aqar;
            this.userManager = userManager;
            //this.usermanager = usermanager;
            this.aqarUser = AqarUser;
        }

        public IActionResult Index()
        {
            List<Aqar> Aqars = aqar.GetAll();
            return View(Aqars);
        }

        public IActionResult GetAqarbyArea(int AqarArea)
        {
            List<Aqar> AqarByArea = aqar.GetByArea(AqarArea);
            return View(AqarByArea);
        }
        [Authorize]
        public IActionResult Applyoffer(int AqarId)
        {
            ViewData["AqarId"]=AqarId;
            return View();
        }
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public IActionResult Applyoffer(ApplyOfferViewModel UserOffer)
        {
            AqarUser offer = new AqarUser();
            offer.UserId = userManager.GetUserId(User);
            offer.AqarId = UserOffer.AqarId;
            offer.Time= DateTime.Now;
            offer.PriceOffer = UserOffer.PriceOffer;
            aqarUser.Add(offer);
            aqarUser.Save();
            return RedirectToAction("Index");
        }

        //public List<AqarUser> GetAllOferrsToAqar(int AqarId)
        //{
        //    List<AqarUser> AllAqars = aqarUser.GetAllAqarOffers(AqarId);
        //    return AllAqars;
        //}
        public List<AqarUser> BestOffers(int AqarId)
        {
            return aqarUser.GetTopOffers(AqarId);
        }
    }
}