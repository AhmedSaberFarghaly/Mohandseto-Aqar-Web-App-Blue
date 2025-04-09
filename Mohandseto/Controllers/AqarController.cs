using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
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
            //new get Top Offers
            List<AqarUser> AllAqarOffers = aqarUser.GetTopOffers(AqarId);

            // List to store the final results
            List<UsersApplyToOffers> Applies = new List<UsersApplyToOffers>();

            // Fetch all users from the database
            var AllUsers = userManager.Users.ToList();
            int serialNumber = 1;
            // Iterate through each offer
            foreach (var offer in AllAqarOffers)
            {
                // Iterate through each user
                foreach (var item in AllUsers)
                {
                    // Check if the offer's UserId matches the user's Id
                    if (offer.UserId == item.Id)
                    {
                        // Create a new instance of UsersApplyToOffers for each match
                        UsersApplyToOffers oneoffer = new UsersApplyToOffers
                        {
                            Id = serialNumber++,
                            Name = item.UserName,
                            Offers = offer.PriceOffer
                        };

                        // Add the new instance to the list
                        Applies.Add(oneoffer);
                    }
                }
            }

            // Pass the result to the view
            ViewData["AllOffers"] = Applies;
            bool isAuthorized = User.Identity.IsAuthenticated;
            ViewBag.IsAuthorized = isAuthorized;
            Aqar AqarData = aqar.GetById(AqarId);
            return View(AqarData);
        }

        public IActionResult GetAqarbyArea(int AqarArea)
        {
            List<Aqar> AqarByArea = aqar.GetByArea(AqarArea);
            return View(AqarByArea);
        }
        //[Authorize]
        //public IActionResult Applyoffer(int AqarId)
        //{
        //    ApplyOfferViewModel AqarOfferData = new ApplyOfferViewModel();

        //    Aqar AqarData = aqar.GetById(AqarId);

        //    AqarOfferData.Area = AqarData.Area;
        //    AqarOfferData.NoOfAqar = AqarData.NoOfAqar;
        //    AqarOfferData.Description = AqarData.Description;
        //    AqarOfferData.EndDate = AqarData.EndDate;
        //    AqarOfferData.Image1 = AqarData.Image1;
        //    AqarOfferData.Image2 = AqarData.Image2;
        //    AqarOfferData.Image3 = AqarData.Image3;
        //    AqarOfferData.Image4 = AqarData.Image4;
        //    AqarOfferData.PostDate = AqarData.PostDate;
        //    AqarOfferData.Price = AqarData.Price;
        //    AqarOfferData.Region = AqarData.Region;
        //    AqarOfferData.State = AqarData.State;
        //    AqarOfferData.Type = AqarData.Type;
        //    return View(AqarOfferData);
        //}
        [HttpGet]
        public IActionResult Applyoffer(int AqarId, int Minprice)
        {
            ViewData["Minprice"] = Minprice;
            ViewData["AqarId"] = AqarId;
            return View();
        }
        [HttpPost]
        public IActionResult Applyoffer(ApplyOfferViewModel Offerdata)
        {
            if (Offerdata.OfferNumber > Offerdata.Minprice)
            {
                AqarUser offer = new AqarUser();
                offer.UserId = userManager.GetUserId(User);
                offer.AqarId = Offerdata.AqarNo;
                offer.Time = DateTime.Now;
                offer.PriceOffer = Offerdata.OfferNumber;
                aqarUser.Add(offer);
                aqarUser.Save();
                return RedirectToAction("Aqarsell", "Aqar");
            }
            ViewData["Minprice"] = Offerdata.Minprice;
            //ModelState.AddModelError("", $"{Offerdata.Minprice}يجب أن يكون العرض المقدم أكبر من قيمة بداية المزايدة");
            return View(Offerdata);
        }
        public List<AqarUser> BestOffers(int AqarId)
        {
            return aqarUser.GetTopOffers(AqarId);
        }
        [HttpGet]
        public IActionResult AddAqar()
        {
            return View();
        }
        [Authorize(Roles = "Admin,Moderator")]

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Add(Aqar AqarData)
        {
            aqar.Add(AqarData);
            aqar.Save();
            return RedirectToAction("Index");
        }
        [Authorize(Roles = "Admin,Moderator")]

        public IActionResult AllAqars()
        {
            List<Aqar> AllAqars = aqar.GetAll();
            return View(AllAqars);
        }
        [HttpGet]
        public IActionResult UpdateAqar(int AqarId)
        {
            Aqar TargetAqar = aqar.GetById(AqarId);
            return View(TargetAqar);
        }
        [Authorize(Roles = "Admin,Moderator")]

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult UpdateAqar(Aqar AqarData)
        {
            aqar.Update(AqarData);
            aqar.Save();
            return RedirectToAction("AllAqars");
        }
        [Authorize(Roles = "Admin,Moderator")]

        [HttpGet]
        public IActionResult ConfirmDelete(int AqarId)
        {
            Aqar GetAqar = aqar.GetById(AqarId);
            return View("ConfirmDelete", GetAqar);
        }
        [Authorize(Roles = "Admin,Moderator")]

        public IActionResult Delete(int AqarId)
        {
            aqar.Delete(AqarId);
            aqar.Save();
            return RedirectToAction("AllAqars");
        }

        public IActionResult UserOrders()
        {
            string UserId = userManager.GetUserId(User);
            List<AqarUser> AllUserData = aqarUser.GetAllUserOffers(UserId);
            List< UserOrdersViewModel> AllUserOrders = new List<UserOrdersViewModel>();

            foreach (var item in AllUserData)
            {
               Aqar AqarData = aqar.GetById(item.AqarId);
                var ordersViewModel = new UserOrdersViewModel();
                ordersViewModel.UserId = UserId;
                ordersViewModel.UserOffer = item.PriceOffer;
                ordersViewModel.AqarId = item.AqarId;
                ordersViewModel.Type = AqarData.Type;
                ordersViewModel.OfferType = AqarData.OfferType;
                ordersViewModel.Target = AqarData.Target;
                ordersViewModel.Area = AqarData.Area;
                ordersViewModel.Region = AqarData.Region;
                ordersViewModel.NoOfRooms = AqarData.NoOfRooms;
                ordersViewModel.NOOfBaths = AqarData.NOOfBaths;
                ordersViewModel.NoOfHalls = AqarData.NoOfHalls;
                ordersViewModel.Description = AqarData.Description;
                ordersViewModel.State = AqarData.State;
                ordersViewModel.Image1 = AqarData.Image1;
                ordersViewModel.Image2= AqarData.Image2;
                ordersViewModel.Image3 = AqarData.Image3;
                ordersViewModel.Image4 = AqarData.Image4;
                ordersViewModel.Image5 = AqarData.Image5;
                ordersViewModel.Record = AqarData.Record;
                ordersViewModel.EndDate = AqarData.EndDate;
                ordersViewModel.Price = AqarData.Price;

                AllUserOrders.Add(ordersViewModel);
            }

            return View(AllUserOrders);
        }
    }
}
