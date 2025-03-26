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
        public IActionResult AqarSell()
        {
            List<Aqar> Aqars = aqar.GetAll();
            return View(Aqars);
        }
        public IActionResult AqarRent()
        {
            return View();
        }
        public IActionResult Details(int AqarId)
        {
            var Usersname = aqarUser.GetTopOffers(AqarId);

            UsersApplyToOffers Applies = new UsersApplyToOffers();

            var AllUsers = userManager.Users.ToList();
            foreach (var offer in Usersname)
            {
                foreach (var item in AllUsers)
                {
                    if (offer.UserId == item.Id)
                    {
                        Applies.Name = item.UserName;
                        Applies.Offers = offer.PriceOffer;
                    }
                }
            }
            ViewData["AllOffers"] = Applies;
            Aqar AqarData = aqar.GetById(AqarId);
            return View(AqarData);
        }

        public IActionResult GetAqarbyArea(int AqarArea)
        {
            List<Aqar> AqarByArea = aqar.GetByArea(AqarArea);
            return View(AqarByArea);
        }
        [Authorize]
        public IActionResult Applyoffer(int AqarId)
        {
            ApplyOfferViewModel AqarOfferData = new ApplyOfferViewModel();

            Aqar AqarData = aqar.GetById(AqarId);

            AqarOfferData.Area = AqarData.Area;
            AqarOfferData.NoOfAqar = AqarData.NoOfAqar;
            AqarOfferData.Description = AqarData.Description;
            AqarOfferData.EndDate = AqarData.EndDate;
            AqarOfferData.Image1 = AqarData.Image1;
            AqarOfferData.Image2 = AqarData.Image2;
            AqarOfferData.Image3 = AqarData.Image3;
            AqarOfferData.Image4 = AqarData.Image4;
            AqarOfferData.PostDate = AqarData.PostDate;
            AqarOfferData.Price = AqarData.Price;
            AqarOfferData.Region = AqarData.Region;
            AqarOfferData.State = AqarData.State;
            AqarOfferData.Type = AqarData.Type;
            //AqarOfferData.AqarUsers = aqarUser.GetTopOffers(AqarData.Id);


            var Usersname = aqarUser.GetTopOffers(AqarId);

            UsersApplyToOffers Applies = new UsersApplyToOffers();

            var AllUsers = userManager.Users.ToList();
            foreach (var offer in Usersname)
            {
                foreach (var item in AllUsers)
                {
                    if (offer.UserId == item.Id)
                    {
                        Applies.Name = item.UserName;
                        Applies.Offers = offer.PriceOffer;
                    }
                }
            }

            ViewData["AllOffers"]= Applies;

            return View(AqarOfferData);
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