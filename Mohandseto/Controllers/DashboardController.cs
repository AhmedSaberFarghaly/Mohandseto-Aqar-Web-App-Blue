using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Mohandseto.Models;
using Mohandseto.Repository.FeedBackRepository;
using Mohandseto.Repository.MarketingRepository;
using Mohandseto.Repository.OffertypeRepository;
using Mohandseto.Repository.OurPartenersRepository;
using Mohandseto.Repository.OwnersRepository;
using Mohandseto.Repository.StateRepository;
using Mohandseto.Repository.TypesofAqarRepository;
using Mohandseto.ViewModel;

namespace Mohandseto.Controllers
{
    [Authorize(Roles = "Admin,Moderator")]
    [EnableRateLimiting("forms")]
    public class DashboardController : Controller
    {
        private readonly IOwnersRepository owners;
        private readonly IOuPartenersRepository partners;
        private readonly IFeedBackRepository feedback;
        private readonly IStateRepository states;
        private readonly ITypesOfAqarRepository types;
        private readonly IOfferTypeRepository offertype;
        private readonly UserManager<ApplicationIdentityUser> userManager;
        private readonly IMarketingRepository marketing;
        private readonly Context context;

        public DashboardController(
                                   IOwnersRepository owners,
                                   IOuPartenersRepository partners,
                                   IFeedBackRepository feedback,
                                   IStateRepository states,
                                   ITypesOfAqarRepository types,
                                   IOfferTypeRepository offertype,
                                   UserManager<ApplicationIdentityUser> userManager,
                                   IMarketingRepository marketing,
                                   Context context
            )
        {
            this.owners = owners;
            this.partners = partners;
            this.feedback = feedback;
            this.states = states;
            this.types = types;
            this.offertype = offertype;
            this.userManager = userManager;
            this.marketing = marketing;
            this.context = context;
        }
        public async Task<IActionResult> IndexAsync()
        {
            try
            {
                ViewData["Available"] = states.GetAvailableCount();
                ViewData["UnAvailable"] = states.GetUnavailableCount();
                ViewData["solid"] = states.GetSoldCount();
               
                var totalUsers = await userManager.Users.CountAsync();

                ViewData["AccountsNumber"] =totalUsers;
                // Get all users sorted by Id descending (most recent first)
                var lastSixUsers = await userManager.Users
                    .OrderByDescending(u => u.Id)
                    .Take(6)
                    .Select(u => new
                    {
                        u.Id,
                        u.UserName,
                        u.Email,
                        u.PhoneNumber
                    })
                    .ToListAsync();

                ViewData["UsersData"] = lastSixUsers;
                return View(states.GetSolid());

            }
            catch (Exception ex)
            {
                // Log error if needed
                return StatusCode(500, new { error = "Failed to retrieve account count" });
            }
        }

        // **********************************     Owners  ********************************
        [HttpGet]
        [Authorize(Roles = "Admin,Moderator")]
        public IActionResult AllOwners(int page = 1, int pageSize = 10)
        {
            pageSize = Math.Clamp(pageSize, 5, 50);
            var query = context.owners
                .AsNoTracking()
                .Where(owner => !owner.delete)
                .OrderByDescending(owner => owner.Id);

            int totalItems = query.Count();
            int totalPages = (int)Math.Ceiling(totalItems / (double)pageSize);
            if (page < 1) page = 1;
            if (page > totalPages) page = totalPages;
            if (totalPages == 0) page = 1;

            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalItems = totalItems;

            return View(query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList());
        }
        [HttpGet]
        [Authorize(Roles = "Admin,Moderator")]
        public IActionResult AddOwners()
        {
            return View();
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Moderator")]
        public IActionResult AddOwners(OwnersViewModel OwnerData)
        {
            if (ModelState.IsValid == true)
            {
                Owners data = new Owners();
                data.Name = OwnerData.Name;
                data.Title = OwnerData.Title;
                data.Email = OwnerData.Email;
                data.Phone = OwnerData.Phone;
                data.Description = OwnerData.Description;
                //data.Photo = photo;

                owners.Add(data);
                owners.Save();
                return RedirectToAction("AllOwners");
            }
            else
            {
                return View(OwnerData);
            }
        }
        [HttpGet]
        [Authorize(Roles = "Admin,Moderator")]
        public IActionResult UpdateOwner(int id)
        {
            Owners owner = owners.GetById(id);
            return View(owner);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Moderator")]
        public IActionResult UpdateOwner(Owners ownerData)
        {
            if(ModelState.IsValid==true)
            { 
            owners.Update(ownerData);
            owners.Save();
            return RedirectToAction("AllOwners");
            }
            else
            {
                return View(ownerData);
            }
        }
        [Authorize(Roles = "Admin,Moderator")]
        public IActionResult OwnerConfirmDelete(int OwnerId)
        {
            Owners data = owners.GetById(OwnerId);
            return View("OwnerConfirmDelete", data);
        }
        [Authorize(Roles = "Admin,Moderator")]
        public IActionResult DeleteOwner(int OwnerId)
        {
            owners.Delete(OwnerId);
            owners.Save();
            return RedirectToAction("AllOwners");
        }

        //**************************************** Parteners ***********************
        [HttpGet]
        [Authorize(Roles = "Admin,Moderator")]
        public IActionResult AllParteners(int page = 1, int pageSize = 10)
        {
            pageSize = Math.Clamp(pageSize, 5, 50);
            var query = context.Parteners
                .AsNoTracking()
                .Where(partner => !partner.delete)
                .OrderByDescending(partner => partner.Id);

            int totalItems = query.Count();
            int totalPages = (int)Math.Ceiling(totalItems / (double)pageSize);
            if (page < 1) page = 1;
            if (page > totalPages) page = totalPages;
            if (totalPages == 0) page = 1;

            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalItems = totalItems;

            return View(query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList());
        }
        [HttpGet]
        [Authorize(Roles = "Admin,Moderator")]
        public IActionResult AddPartener()
        {
            return View();
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Moderator")]
        public IActionResult AddPartener(OurParteners PartenerData)
        {
            if (ModelState.IsValid == true)
            {
                partners.Add(PartenerData);
                partners.Save();
                return RedirectToAction("AllParteners");
            }
            else
            {
                return View(PartenerData);
            }
        }

        [HttpGet]
        [Authorize(Roles = "Admin,Moderator")]
        public IActionResult UpdatePartener(int partenerId)
        {
            OurParteners data = partners.GetById(partenerId);
            return View(data);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Moderator")]
        public IActionResult UpdatePartener(OurParteners partenerData)
        {
            if (ModelState.IsValid == true)
            {
                partners.Update(partenerData);
                partners.Save();
                return RedirectToAction("AllParteners");
            }
            else
            {
                return View(partenerData);
            }
        }
        [Authorize(Roles = "Admin,Moderator")]
        public IActionResult PartenerConfirmDelete(int PartenerId)
        {
            OurParteners data = partners.GetById(PartenerId);
            return View("PartenerConfirmDelete", data);
        }
        [Authorize(Roles = "Admin,Moderator")]
        public IActionResult DeletePartener(int PartenerId)
        {
            partners.Delete(PartenerId);
            partners.Save();
            return RedirectToAction("AllParteners");
        }

        // **********************************     FeedBack  ********************************
        [Authorize(Roles = "Admin,Moderator")]
        public IActionResult AllFeedBacks(int page = 1, int pageSize = 10)
        {
            pageSize = Math.Clamp(pageSize, 5, 50);
            var query = context.FeedBacks
                .AsNoTracking()
                .OrderByDescending(item => item.Id);

            int totalItems = query.Count();
            int totalPages = (int)Math.Ceiling(totalItems / (double)pageSize);
            if (page < 1) page = 1;
            if (page > totalPages) page = totalPages;
            if (totalPages == 0) page = 1;

            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalItems = totalItems;

            return View(query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList());
        }
       
        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult AddFeedback(FeedBack UserFeedback)
        {
            if (UserFeedback != null)
            {
                FeedBack data = new FeedBack();
          
                data.Subject = UserFeedback.Subject;
                data.Body = UserFeedback.Body;
                data.Name = UserFeedback.Name;
                data.Email = UserFeedback.Email;

                feedback.Add(data);
                feedback.Save();
                return RedirectToAction("Index", "Home");

            }
            return RedirectToAction("Contact", "Home");

        }
        [Authorize(Roles = "Admin,Moderator")]
        public IActionResult FeedbackConfirmDelete(int id)
        {
            FeedBack data = feedback.GetById(id);
            return View("FeedbackConfirmDelete", data);
        }
        [Authorize(Roles = "Admin,Moderator")]
        public IActionResult DeleteFeedback(int id)
        {
            feedback.Delete(id);
            feedback.Save();
            return RedirectToAction("AllFeedBacks");
        }
        // **********************************     Navigation  ********************************
        [Authorize(Roles = "Admin,Moderator")]
        public IActionResult navigation()
        {
            ViewBag.Types = types.GetAll();
            ViewBag.offerTypes = offertype.GetAll();
            ViewBag.States = states.GetAll();
            return View();
        }
        [Authorize(Roles = "Admin,Moderator")]
        public IActionResult AddType()
        {
            return View();
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Moderator")]
        public IActionResult AddType(TypesOfAqar TypeData)
        {
            if (ModelState.IsValid==true)
            {
                types.Add(TypeData);
                types.Save();
                return RedirectToAction("navigation");
            }
            return View(TypeData);
        }
        [HttpGet]
        [Authorize(Roles = "Admin,Moderator")]
        public IActionResult UpdateType(int Id)
        {
            TypesOfAqar orgData = types.GetAll().FirstOrDefault(t=>t.Id== Id);
            return View(orgData);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Moderator")]
        public IActionResult UpdateType(TypesOfAqar Typedata)
        {
            if (ModelState.IsValid == true)
            {
                types.Update(Typedata);
                types.Save();
                return RedirectToAction("Navigation");
            }
            return View(Typedata);
        }
        [Authorize(Roles = "Admin,Moderator")]
        public IActionResult TypeConfirmDelete(int Id)
        {
            TypesOfAqar data = types.GetAll().FirstOrDefault(t=>t.Id==Id);
            return View("TypeConfirmDelete", data);
         
        }
        [Authorize(Roles = "Admin,Moderator")]
        public IActionResult DeleteType(int Id)
        {
            types.Delete(Id);
            types.Save();
            return RedirectToAction("Navigation");
        }

        //************************************ Offer Type ************************
        [Authorize(Roles = "Admin,Moderator")]
        public IActionResult AddOfferType()
        {
            return View();
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Moderator")]
        public IActionResult AddOfferType(OfferType offerTypeData)
        {
            if (ModelState.IsValid == true)
            {
                offertype.Add(offerTypeData);
                offertype.Save();
                return RedirectToAction("navigation");
            }
            return View(offerTypeData);
        }
        [HttpGet]
        [Authorize(Roles = "Admin,Moderator")]
        public IActionResult UpdateOfferType(int Id)
        {
            OfferType orgData = offertype.GetAll().FirstOrDefault(t => t.Id == Id);
            return View(orgData);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Moderator")]
        public IActionResult UpdateOfferType(OfferType offerTypeData)
        {
            if (ModelState.IsValid == true)
            {
                offertype.Update(offerTypeData);
                offertype.Save();
                return RedirectToAction("Navigation");
            }
            return View(offerTypeData);
        }
        [Authorize(Roles = "Admin,Moderator")]
        public IActionResult OfferTypeConfirmDelete(int Id)
        {
            OfferType data = offertype.GetAll().FirstOrDefault(t => t.Id == Id);
            return View("OfferTypeConfirmDelete", data);

        }
        [Authorize(Roles = "Admin,Moderator")]
        public IActionResult DeleteOfferType(int Id)
        {
            offertype.Delete(Id);
            offertype.Save();
            return RedirectToAction("Navigation");
        }

        //******************* state Section ******************
        [Authorize(Roles = "Admin,Moderator")]
        public IActionResult AddState()
        {
            return View();
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Moderator")]
        public IActionResult AddState(States StateData)
        {
            if (ModelState.IsValid == true)
            {
                states.Add(StateData);
                states.Save();
                return RedirectToAction("navigation");
            }
            return View(StateData);
        }
        [HttpGet]
        [Authorize(Roles = "Admin,Moderator")]
        public IActionResult UpdateState(int Id)
        {
            States orgData = states.GetAll().FirstOrDefault(t => t.Id == Id);
            return View(orgData);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Moderator")]
        public IActionResult UpdateState(States StateData)
        {
            if (ModelState.IsValid == true)
            {
                states.Update(StateData);
                states.Save();
                return RedirectToAction("Navigation");
            }
            return View(StateData);
        }
        [Authorize(Roles = "Admin,Moderator")]
        public IActionResult StateConfirmDelete(int Id)
        {
            States data = states.GetAll().FirstOrDefault(t => t.Id == Id);
            return View("StateConfirmDelete", data);

        }
        [Authorize(Roles = "Admin,Moderator")]
        public IActionResult DeleteState(int Id)
        {
            states.Delete(Id);
            states.Save();
            return RedirectToAction("Navigation");
        }

        public IActionResult HardDelete()
        {
            return View("ConfirmHardDelete");
        }
       
        public IActionResult HardDelete(int Id)
        {
            return RedirectToAction("index");
        }
        //******************************** Marketing *************************
        [Authorize(Roles = "Admin,Moderator")]
        public IActionResult AllMarketingRequest(int page = 1, int pageSize = 10)
        {
            pageSize = Math.Clamp(pageSize, 5, 50);
            var query = context.Marketing
                .AsNoTracking()
                .Where(item => !item.softDelete)
                .OrderByDescending(item => item.Id);

            int totalItems = query.Count();
            int totalPages = (int)Math.Ceiling(totalItems / (double)pageSize);
            if (page < 1) page = 1;
            if (page > totalPages) page = totalPages;
            if (totalPages == 0) page = 1;

            var requests = query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalItems = totalItems;

            return View(requests);

        }

        [Authorize(Roles = "Admin,Moderator")]
        public IActionResult SoftDeleteMarketingRequst(int Id)
        {
            marketing.SoftDelete(Id);
            marketing.save();
            return RedirectToAction("AllMarketingRequest");
        }
        [Authorize(Roles = "Admin")]
        public IActionResult HardDeleteMarketingRequst(int Id)
        {
            marketing.Delete(Id);
            marketing.save();
            return RedirectToAction("AllMarketingRequest");
        }
        [Authorize(Roles = "Admin,Moderator")]
        public IActionResult UpdateStateOfMarketingRequest(int Id ,string NewState)
        {
            return View();
        }

    }

  
}
