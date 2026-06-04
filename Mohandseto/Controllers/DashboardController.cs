using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Mohandseto.Models;
using Mohandseto.Repository.FeedBackRepository;
using Mohandseto.Repository.MarketingRepository;
using Mohandseto.Repository.OffertypeRepository;
using Mohandseto.Repository.OurPartenersRepository;
using Mohandseto.Repository.OwnersRepository;
using Mohandseto.Repository.StateRepository;
using Mohandseto.Repository.TypesofAqarRepository;
using Mohandseto.ViewModel;
using System.Text;
using System.Text.Json;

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
        private readonly IWebHostEnvironment webHostEnvironment;
        private readonly IMemoryCache cache;

        public DashboardController(
                                   IOwnersRepository owners,
                                   IOuPartenersRepository partners,
                                   IFeedBackRepository feedback,
                                   IStateRepository states,
                                   ITypesOfAqarRepository types,
                                   IOfferTypeRepository offertype,
                                   UserManager<ApplicationIdentityUser> userManager,
                                   IMarketingRepository marketing,
                                   Context context,
                                   IWebHostEnvironment webHostEnvironment,
                                   IMemoryCache cache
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
            this.webHostEnvironment = webHostEnvironment;
            this.cache = cache;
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
            ViewBag.Targets = context.AqarTargets
                .AsNoTracking()
                .Where(item => !item.SoftDelete)
                .OrderBy(item => item.DisplayOrder)
                .ThenBy(item => item.Name)
                .ToList();
            ViewBag.Regions = context.AqarRegions
                .AsNoTracking()
                .Where(item => !item.SoftDelete)
                .OrderBy(item => item.DisplayOrder)
                .ThenBy(item => item.Name)
                .ToList();
            ViewBag.SadatMaps = context.SadatMaps
                .AsNoTracking()
                .Where(item => !item.SoftDelete)
                .OrderBy(item => item.DisplayOrder)
                .ThenBy(item => item.RegionName)
                .ToList();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Moderator")]
        public IActionResult AddTarget(AqarTarget target)
        {
            if (!string.IsNullOrWhiteSpace(target.Name))
            {
                target.Name = target.Name.Trim();
                context.AqarTargets.Add(target);
                context.SaveChanges();
                ClearLookupCache();
            }

            return RedirectToAction("navigation");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Moderator")]
        public IActionResult UpdateTarget(AqarTarget target)
        {
            var existing = context.AqarTargets.FirstOrDefault(item => item.Id == target.Id && !item.SoftDelete);
            if (existing == null) return NotFound();

            existing.Name = target.Name.Trim();
            existing.DisplayOrder = target.DisplayOrder;
            context.SaveChanges();
            ClearLookupCache();
            return RedirectToAction("navigation");
        }

        [Authorize(Roles = "Admin,Moderator")]
        public IActionResult DeleteTarget(int id)
        {
            var target = context.AqarTargets.FirstOrDefault(item => item.Id == id);
            if (target == null) return NotFound();

            target.SoftDelete = true;
            context.SaveChanges();
            ClearLookupCache();
            return RedirectToAction("navigation");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Moderator")]
        public IActionResult AddRegion(AqarRegion region)
        {
            if (!string.IsNullOrWhiteSpace(region.Name))
            {
                region.Name = region.Name.Trim();
                context.AqarRegions.Add(region);
                context.SaveChanges();
                ClearLookupCache();
            }

            return RedirectToAction("navigation");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Moderator")]
        public IActionResult UpdateRegion(AqarRegion region)
        {
            var existing = context.AqarRegions.FirstOrDefault(item => item.Id == region.Id && !item.SoftDelete);
            if (existing == null) return NotFound();

            existing.Name = region.Name.Trim();
            existing.DisplayOrder = region.DisplayOrder;
            context.SaveChanges();
            ClearLookupCache();
            return RedirectToAction("navigation");
        }

        [Authorize(Roles = "Admin,Moderator")]
        public IActionResult DeleteRegion(int id)
        {
            var region = context.AqarRegions.FirstOrDefault(item => item.Id == id);
            if (region == null) return NotFound();

            region.SoftDelete = true;
            context.SaveChanges();
            ClearLookupCache();
            return RedirectToAction("navigation");
        }

        private void ClearLookupCache()
        {
            cache.Remove("lookups:aqar-targets");
            cache.Remove("lookups:aqar-regions");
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
                .Include(item => item.ApplicationIdentityUsers)
                .Where(item => !item.softDelete)
                .OrderByDescending(item => item.CreatedAt)
                .ThenByDescending(item => item.Id);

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
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult UpdateStateOfMarketingRequest(int Id, string NewState)
        {
            var request = context.Marketing.FirstOrDefault(item => item.Id == Id && !item.softDelete);
            if (request == null) return NotFound();

            request.Action = string.IsNullOrWhiteSpace(NewState) ? request.Action : NewState.Trim();
            request.UpdatedAt = DateTime.Now;
            context.SaveChanges();
            return RedirectToAction("AllMarketingRequest");
        }

        //******************************** Purchase Requests *************************
        [Authorize(Roles = "Admin,Moderator")]
        public IActionResult AllPurchaseRequests(int page = 1, int pageSize = 10, string status = "All")
        {
            pageSize = Math.Clamp(pageSize, 5, 50);

            var query = context.PurchaseRequests
                .AsNoTracking()
                .Include(item => item.ApplicationIdentityUsers)
                .Include(item => item.Interests)
                    .ThenInclude(item => item.ApplicationIdentityUsers)
                .Where(item => !item.SoftDelete);

            if (!string.Equals(status, "All", StringComparison.OrdinalIgnoreCase))
            {
                query = query.Where(item => item.Status == status);
            }

            query = query.OrderByDescending(item => item.CreatedAt).ThenByDescending(item => item.Id);

            int totalItems = query.Count();
            int totalPages = (int)Math.Ceiling(totalItems / (double)pageSize);
            if (page < 1) page = 1;
            if (page > totalPages) page = totalPages;
            if (totalPages == 0) page = 1;

            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalItems = totalItems;
            ViewBag.SelectedStatus = status;

            return View(query.Skip((page - 1) * pageSize).Take(pageSize).ToList());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Moderator")]
        public IActionResult UpdatePurchaseRequest(int id, string status, bool isVisible, string? adminNote)
        {
            var request = context.PurchaseRequests.FirstOrDefault(item => item.Id == id && !item.SoftDelete);
            if (request == null) return NotFound();

            request.Status = string.IsNullOrWhiteSpace(status) ? request.Status : status.Trim();
            request.IsVisible = isVisible;
            request.AdminNote = adminNote;
            request.UpdatedAt = DateTime.Now;
            context.SaveChanges();

            return RedirectToAction("AllPurchaseRequests");
        }

        [Authorize(Roles = "Admin,Moderator")]
        public IActionResult SoftDeletePurchaseRequest(int id)
        {
            var request = context.PurchaseRequests.FirstOrDefault(item => item.Id == id);
            if (request == null) return NotFound();

            request.SoftDelete = true;
            request.UpdatedAt = DateTime.Now;
            context.SaveChanges();
            return RedirectToAction("AllPurchaseRequests");
        }

        [Authorize(Roles = "Admin")]
        public IActionResult HardDeletePurchaseRequest(int id)
        {
            var request = context.PurchaseRequests.FirstOrDefault(item => item.Id == id);
            if (request == null) return NotFound();

            context.PurchaseRequests.Remove(request);
            context.SaveChanges();
            return RedirectToAction("AllPurchaseRequests");
        }

        //******************************** Slider *************************
        [Authorize(Roles = "Admin,Moderator")]
        public IActionResult AdSlides(int page = 1, int pageSize = 10)
        {
            pageSize = Math.Clamp(pageSize, 5, 50);
            var query = context.AdSlides
                .AsNoTracking()
                .Where(item => !item.SoftDelete)
                .OrderBy(item => item.DisplayOrder)
                .ThenByDescending(item => item.Id);

            int totalItems = query.Count();
            int totalPages = (int)Math.Ceiling(totalItems / (double)pageSize);
            if (page < 1) page = 1;
            if (page > totalPages) page = totalPages;
            if (totalPages == 0) page = 1;

            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalItems = totalItems;

            return View(query.Skip((page - 1) * pageSize).Take(pageSize).ToList());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Moderator")]
        public async Task<IActionResult> SaveAdSlide(AdSlide slide, IFormFile? imageFile)
        {
            if (imageFile != null && imageFile.Length > 0)
            {
                ModelState.Remove(nameof(slide.ImageUrl));
            }

            if (imageFile == null && string.IsNullOrWhiteSpace(slide.ImageUrl))
            {
                ModelState.AddModelError(nameof(slide.ImageUrl), "اختر صورة للسلايدر أو أضف رابط صورة.");
            }

            if (!ModelState.IsValid)
            {
                return RedirectToAction("AdSlides");
            }

            if (imageFile != null && imageFile.Length > 0)
            {
                slide.ImageUrl = await SaveDashboardImage(imageFile, "photos/slider");
            }

            if (slide.Id == 0)
            {
                slide.CreatedAt = DateTime.Now;
                context.AdSlides.Add(slide);
            }
            else
            {
                var existing = context.AdSlides.FirstOrDefault(item => item.Id == slide.Id && !item.SoftDelete);
                if (existing == null) return NotFound();

                existing.Title = slide.Title;
                existing.Subtitle = slide.Subtitle;
                if (!string.IsNullOrWhiteSpace(slide.ImageUrl))
                {
                    existing.ImageUrl = slide.ImageUrl;
                }
                existing.LinkUrl = slide.LinkUrl;
                existing.DisplayOrder = slide.DisplayOrder;
                existing.IsActive = slide.IsActive;
                existing.UpdatedAt = DateTime.Now;
            }

            context.SaveChanges();
            return RedirectToAction("AdSlides");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Moderator")]
        public async Task<IActionResult> SaveSadatMap(SadatMap map, IFormFile? mapFile)
        {
            var hasNewFile = mapFile != null && mapFile.Length > 0;
            if (hasNewFile)
            {
                ModelState.Remove(nameof(map.FilePath));
            }

            if (map.Id == 0 && !hasNewFile)
            {
                ModelState.AddModelError(nameof(map.FilePath), "اختر ملف الخريطة.");
            }

            if (string.IsNullOrWhiteSpace(map.RegionName))
            {
                ModelState.AddModelError(nameof(map.RegionName), "اكتب اسم المنطقة.");
            }

            if (!ModelState.IsValid)
            {
                return RedirectToAction("navigation");
            }

            if (hasNewFile && mapFile != null)
            {
                var saved = await SaveDashboardMapFile(mapFile, "uploads/sadat-maps");
                map.FilePath = saved.FilePath;
                map.OriginalFileName = saved.OriginalFileName;
                map.ContentType = saved.ContentType;
                map.FileSize = saved.FileSize;
            }

            if (map.Id == 0)
            {
                map.RegionName = map.RegionName.Trim();
                map.CreatedAt = DateTime.Now;
                context.SadatMaps.Add(map);
            }
            else
            {
                var existing = context.SadatMaps.FirstOrDefault(item => item.Id == map.Id && !item.SoftDelete);
                if (existing == null) return NotFound();

                existing.RegionName = map.RegionName.Trim();
                existing.Title = map.Title;
                existing.Description = map.Description;
                existing.DisplayOrder = map.DisplayOrder;
                existing.IsActive = map.IsActive;
                existing.UpdatedAt = DateTime.Now;

                if (!string.IsNullOrWhiteSpace(map.FilePath))
                {
                    existing.FilePath = map.FilePath;
                    existing.OriginalFileName = map.OriginalFileName;
                    existing.ContentType = map.ContentType;
                    existing.FileSize = map.FileSize;
                }
            }

            context.SaveChanges();
            return RedirectToAction("navigation");
        }

        [Authorize(Roles = "Admin,Moderator")]
        public IActionResult DeleteSadatMap(int id)
        {
            var map = context.SadatMaps.FirstOrDefault(item => item.Id == id);
            if (map == null) return NotFound();

            map.SoftDelete = true;
            map.UpdatedAt = DateTime.Now;
            context.SaveChanges();

            return RedirectToAction("navigation");
        }

        private async Task<string> SaveDashboardImage(IFormFile file, string folderPath)
        {
            var allowedExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                ".jpg",
                ".jpeg",
                ".png",
                ".webp",
                ".gif"
            };

            var extension = Path.GetExtension(file.FileName);
            if (!allowedExtensions.Contains(extension))
            {
                throw new InvalidOperationException("نوع الصورة غير مدعوم.");
            }

            const long maxBytes = 15 * 1024 * 1024;
            if (file.Length > maxBytes)
            {
                throw new InvalidOperationException("حجم الصورة كبير جداً.");
            }

            string uploadsRoot = Path.Combine(webHostEnvironment.WebRootPath, folderPath);
            Directory.CreateDirectory(uploadsRoot);

            string safeFileName = Path.GetFileNameWithoutExtension(file.FileName);
            foreach (char invalid in Path.GetInvalidFileNameChars())
            {
                safeFileName = safeFileName.Replace(invalid, '-');
            }

            string uniqueFileName = $"{Guid.NewGuid():N}_{safeFileName}{extension}";
            string filePath = Path.Combine(uploadsRoot, uniqueFileName);

            await using var stream = new FileStream(filePath, FileMode.Create);
            await file.CopyToAsync(stream);

            return "/" + Path.Combine(folderPath, uniqueFileName).Replace("\\", "/");
        }

        private async Task<SadatMapUploadResult> SaveDashboardMapFile(IFormFile file, string folderPath)
        {
            var allowedExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                ".pdf"
            };

            var extension = Path.GetExtension(file.FileName);
            if (!allowedExtensions.Contains(extension))
            {
                throw new InvalidOperationException("يجب رفع ملف PDF للخريطة.");
            }

            const long maxBytes = 25 * 1024 * 1024;
            if (file.Length > maxBytes)
            {
                throw new InvalidOperationException("حجم ملف الخريطة كبير جداً.");
            }

            string uploadsRoot = Path.Combine(webHostEnvironment.WebRootPath, folderPath);
            Directory.CreateDirectory(uploadsRoot);

            string safeFileName = Path.GetFileNameWithoutExtension(file.FileName);
            foreach (char invalid in Path.GetInvalidFileNameChars())
            {
                safeFileName = safeFileName.Replace(invalid, '-');
            }

            string uniqueFileName = $"{Guid.NewGuid():N}_{safeFileName}{extension}";
            string filePath = Path.Combine(uploadsRoot, uniqueFileName);

            await using var stream = new FileStream(filePath, FileMode.Create);
            await file.CopyToAsync(stream);

            return new SadatMapUploadResult(
                "/" + Path.Combine(folderPath, uniqueFileName).Replace("\\", "/"),
                Path.GetFileName(file.FileName),
                file.ContentType,
                file.Length);
        }

        private sealed record SadatMapUploadResult(
            string FilePath,
            string OriginalFileName,
            string? ContentType,
            long FileSize);

        [Authorize(Roles = "Admin,Moderator")]
        public IActionResult DeleteAdSlide(int id)
        {
            var slide = context.AdSlides.FirstOrDefault(item => item.Id == id);
            if (slide == null) return NotFound();

            slide.SoftDelete = true;
            slide.UpdatedAt = DateTime.Now;
            context.SaveChanges();
            return RedirectToAction("AdSlides");
        }

        //******************************** Permissions *************************
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> UserPermissions(string? userId)
        {
            var users = await userManager.Users
                .AsNoTracking()
                .OrderBy(item => item.UserName)
                .Select(item => new { item.Id, item.UserName, item.Email, item.PermissionsJson })
                .ToListAsync();

            ViewBag.Users = users;
            var selected = string.IsNullOrWhiteSpace(userId)
                ? users.FirstOrDefault()
                : users.FirstOrDefault(item => item.Id == userId);

            if (selected == null)
            {
                return View(new UserPermissionsViewModel());
            }

            return View(new UserPermissionsViewModel
            {
                UserId = selected.Id,
                UserName = selected.UserName ?? selected.Email ?? "User",
                Email = selected.Email,
                Permissions = BuildPermissions(selected.PermissionsJson)
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> SaveUserPermissions(string userId, IFormCollection form)
        {
            var user = await userManager.FindByIdAsync(userId);
            if (user == null) return NotFound();

            var permissions = EmptyPermissions();
            foreach (var feature in permissions.Keys.ToList())
            {
                foreach (var action in permissions[feature].Keys.ToList())
                {
                    permissions[feature][action] = form.ContainsKey($"perm_{feature}_{action}");
                }
            }

            user.PermissionsJson = JsonSerializer.Serialize(permissions);
            await userManager.UpdateAsync(user);
            return RedirectToAction("UserPermissions", new { userId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Moderator")]
        public IActionResult UpdateAqarRank(int id, int typeRank, int targetRank, int regionRank, bool isFeatured)
        {
            var entity = context.Aqars.FirstOrDefault(item => item.Id == id && !item.SoftDelete);
            if (entity == null) return NotFound();

            entity.IsFeatured = isFeatured;

            ReorderAqarsInGroup(
                context.Aqars.Where(item => !item.SoftDelete && item.OfferType == entity.OfferType),
                id,
                Math.Max(1, targetRank),
                item => item.TargetRank,
                (item, rank) => item.TargetRank = rank);

            ReorderAqarsInGroup(
                context.Aqars.Where(item => !item.SoftDelete && item.Type == entity.Type),
                id,
                Math.Max(1, typeRank),
                item => item.TypeRank,
                (item, rank) => item.TypeRank = rank);

            ReorderAqarsInGroup(
                context.Aqars.Where(item => !item.SoftDelete && item.Region == entity.Region),
                id,
                Math.Max(1, regionRank),
                item => item.RegionRank,
                (item, rank) => item.RegionRank = rank);

            context.SaveChanges();
            return RedirectToAction("AllAqars", "Aqar");
        }

        private static void ReorderAqarsInGroup(
            IQueryable<Aqar> groupQuery,
            int movedAqarId,
            int requestedRank,
            Func<Aqar, int> getRank,
            Action<Aqar, int> setRank)
        {
            var orderedGroup = groupQuery
                .AsEnumerable()
                .OrderBy(item => getRank(item) <= 0 ? int.MaxValue : getRank(item))
                .ThenByDescending(item => item.PostDate)
                .ThenByDescending(item => item.Id)
                .ToList();

            var movedItem = orderedGroup.FirstOrDefault(item => item.Id == movedAqarId);
            if (movedItem == null)
            {
                return;
            }

            orderedGroup.Remove(movedItem);
            int insertIndex = Math.Clamp(requestedRank - 1, 0, orderedGroup.Count);
            orderedGroup.Insert(insertIndex, movedItem);

            for (int index = 0; index < orderedGroup.Count; index++)
            {
                setRank(orderedGroup[index], index + 1);
            }
        }

        [HttpGet]
        [Authorize(Roles = "Admin,Moderator")]
        public async Task<IActionResult> Statistics()
        {
            return View(await BuildStatisticsAsync());
        }

        [HttpGet]
        [Authorize(Roles = "Admin,Moderator")]
        public async Task<IActionResult> StatisticsReport()
        {
            return View(await BuildStatisticsAsync());
        }

        [HttpGet]
        [Authorize(Roles = "Admin,Moderator")]
        public async Task<IActionResult> ExportStatisticsCsv()
        {
            var model = await BuildStatisticsAsync();
            var csv = new StringBuilder();
            csv.AppendLine("Section,Name,Count");
            AppendCsvRows(csv, "Types", model.ByType);
            AppendCsvRows(csv, "Offer Types", model.ByOfferType);
            AppendCsvRows(csv, "Targets", model.ByTarget);
            AppendCsvRows(csv, "Regions", model.ByRegion);
            AppendCsvRows(csv, "Area Ranges", model.ByAreaRange);
            AppendCsvRows(csv, "Price Ranges", model.ByPriceRange);

            var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv.ToString())).ToArray();
            return File(bytes, "text/csv; charset=utf-8", $"mohandseto-statistics-{DateTime.Now:yyyyMMdd-HHmm}.csv");
        }

        private async Task<DashboardStatisticsViewModel> BuildStatisticsAsync()
        {
            var aqars = context.Aqars.AsNoTracking().Where(item => !item.SoftDelete);
            var model = new DashboardStatisticsViewModel
            {
                TotalAqars = await aqars.CountAsync(),
                FeaturedAqars = await aqars.CountAsync(item => item.IsFeatured),
                PurchaseRequests = await context.PurchaseRequests.AsNoTracking().CountAsync(item => !item.SoftDelete),
                MarketingRequests = await context.Marketing.AsNoTracking().CountAsync(item => !item.softDelete)
            };

            model.ByType = await aqars
                .GroupBy(item => item.TypesOfAqar != null ? item.TypesOfAqar.Name : "غير محدد")
                .Select(group => new DashboardStatRow { Name = group.Key, Count = group.Count() })
                .OrderByDescending(item => item.Count)
                .ToListAsync();

            model.ByOfferType = await aqars
                .GroupBy(item => item.offerType != null ? item.offerType.Name : "غير محدد")
                .Select(group => new DashboardStatRow { Name = group.Key, Count = group.Count() })
                .OrderByDescending(item => item.Count)
                .ToListAsync();

            model.ByTarget = await aqars
                .GroupBy(item => string.IsNullOrWhiteSpace(item.Target) ? "غير محدد" : item.Target)
                .Select(group => new DashboardStatRow { Name = group.Key, Count = group.Count() })
                .OrderByDescending(item => item.Count)
                .ToListAsync();

            model.ByRegion = await aqars
                .GroupBy(item => string.IsNullOrWhiteSpace(item.Region) ? "غير محدد" : item.Region)
                .Select(group => new DashboardStatRow { Name = group.Key, Count = group.Count() })
                .OrderByDescending(item => item.Count)
                .ToListAsync();

            model.ByAreaRange = await aqars
                .GroupBy(item => item.Area < 100 ? "أقل من 100 م" :
                                 item.Area < 200 ? "100 - 199 م" :
                                 item.Area < 300 ? "200 - 299 م" :
                                 item.Area < 500 ? "300 - 499 م" : "500 م فأكثر")
                .Select(group => new DashboardStatRow { Name = group.Key, Count = group.Count() })
                .ToListAsync();

            model.ByPriceRange = await aqars
                .GroupBy(item => item.Price < 500000 ? "أقل من 500 ألف" :
                                 item.Price < 1000000 ? "500 ألف - أقل من مليون" :
                                 item.Price < 2000000 ? "مليون - أقل من 2 مليون" :
                                 item.Price < 5000000 ? "2 مليون - أقل من 5 مليون" : "5 مليون فأكثر")
                .Select(group => new DashboardStatRow { Name = group.Key, Count = group.Count() })
                .ToListAsync();

            return model;
        }

        private static void AppendCsvRows(StringBuilder csv, string section, IEnumerable<DashboardStatRow> rows)
        {
            foreach (var row in rows)
            {
                csv.AppendLine($"{Csv(section)},{Csv(row.Name)},{row.Count}");
            }
        }

        private static string Csv(string value)
        {
            return $"\"{value.Replace("\"", "\"\"")}\"";
        }

        private static Dictionary<string, Dictionary<string, bool>> BuildPermissions(string? json)
        {
            var permissions = EmptyPermissions();
            if (string.IsNullOrWhiteSpace(json)) return permissions;

            try
            {
                var saved = JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, bool>>>(json);
                if (saved == null) return permissions;

                foreach (var feature in permissions.Keys.ToList())
                {
                    if (!saved.TryGetValue(feature, out var featurePermissions)) continue;
                    foreach (var action in permissions[feature].Keys.ToList())
                    {
                        if (featurePermissions.TryGetValue(action, out var allowed))
                        {
                            permissions[feature][action] = allowed;
                        }
                    }
                }
            }
            catch
            {
                return permissions;
            }

            return permissions;
        }

        private static Dictionary<string, Dictionary<string, bool>> EmptyPermissions()
        {
            string[] features =
            [
                "dashboard",
                "properties",
                "adSlides",
                "purchaseRequests",
                "marketingRequests",
                "users",
                "partners",
                "owners",
                "feedback",
                "lookups"
            ];
            string[] actions = ["view", "add", "edit", "delete"];

            return features.ToDictionary(
                feature => feature,
                feature => actions.ToDictionary(action => action, _ => false));
        }

    }

  
}
