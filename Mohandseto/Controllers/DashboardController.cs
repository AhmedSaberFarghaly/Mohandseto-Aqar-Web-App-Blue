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
using Mohandseto.Services;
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
        private readonly CrmContentMirror crmMirror;
        private readonly CrmCatalogService crmCatalogService;
        private readonly CrmBroadcastService crmBroadcastService;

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
                                   IMemoryCache cache,
                                   CrmContentMirror crmMirror,
                                   CrmCatalogService crmCatalogService,
                                   CrmBroadcastService crmBroadcastService
            )
        {
            this.crmMirror = crmMirror;
            this.crmCatalogService = crmCatalogService;
            this.crmBroadcastService = crmBroadcastService;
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

        // Mirrors AqarController's lookup cache so navigation() (the admin's landing
        // page after every Type/OfferType/State edit) does not re-run the same query
        // AddAqar/UpdateAqar already cache. Cache keys and invalidation live with
        // AqarController.TypesCacheKey and friends so both controllers stay in sync.
        private static readonly TimeSpan LookupCacheLifetime = TimeSpan.FromMinutes(10);

        private List<T> GetCachedEntities<T>(string key, Func<List<T>> load) =>
            cache.GetOrCreate(key, entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = LookupCacheLifetime;
                return load();
            }) ?? new List<T>();

        public async Task<IActionResult> IndexAsync()
        {
            try
            {
                // One grouped query for the three status tiles, which each used to run their
                // own COUNT with a join to the states table.
                var statusCounts = await context.Aqars
                    .AsNoTracking()
                    .Where(a => a.state != null && (!a.SoftDelete || a.state.Name == "تم البيع"))
                    .GroupBy(a => new { a.state.Name, a.SoftDelete })
                    .Select(group => new { group.Key.Name, group.Key.SoftDelete, Count = group.Count() })
                    .ToListAsync();

                ViewData["Available"] = statusCounts
                    .Where(row => row.Name == "متاح" && !row.SoftDelete)
                    .Sum(row => row.Count);
                ViewData["UnAvailable"] = statusCounts
                    .Where(row => row.Name == "غير متاح" && !row.SoftDelete)
                    .Sum(row => row.Count);
                ViewData["solid"] = statusCounts
                    .Where(row => row.Name == "تم البيع")
                    .Sum(row => row.Count);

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
                return View(await states.GetSolidAsync());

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
        public async Task<IActionResult> AllOwners(int page = 1, int pageSize = 10)
        {
            pageSize = Math.Clamp(pageSize, 5, 50);
            var query = context.owners
                .AsNoTracking()
                .Where(owner => !owner.delete)
                .OrderByDescending(owner => owner.Id);

            int totalItems = await query.CountAsync();
            int totalPages = (int)Math.Ceiling(totalItems / (double)pageSize);
            if (page < 1) page = 1;
            if (page > totalPages) page = totalPages;
            if (totalPages == 0) page = 1;

            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalItems = totalItems;

            return View(await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync());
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
        // Superseded by SharedLookups (partners section), which shows the same partners
        // live from the CRM instead of this screen's local-SQL-only snapshot. Kept as
        // redirects so a bookmarked or externally linked URL still lands correctly.
        [HttpGet]
        [Authorize(Roles = "Admin,Moderator")]
        [RequirePermission("partners", "view")]
        public IActionResult AllParteners()
        {
            return RedirectToAction(nameof(SharedLookups), "Dashboard", null, "partners");
        }
        [HttpGet]
        [Authorize(Roles = "Admin,Moderator")]
        [RequirePermission("partners", "add")]
        public IActionResult AddPartener()
        {
            return RedirectToAction(nameof(SharedLookups), "Dashboard", null, "partners");
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Moderator")]
        [RequirePermission("partners", "add")]
        public async Task<IActionResult> AddPartener(OurParteners PartenerData)
        {
            if (ModelState.IsValid == true)
            {
                partners.Add(PartenerData);
                partners.Save();
                cache.Remove(AqarController.PartnersCacheKey);
                await PublishPartnerAsync(PartenerData);
                return RedirectToAction("AllParteners");
            }
            else
            {
                return View(PartenerData);
            }
        }

        [HttpGet]
        [Authorize(Roles = "Admin,Moderator")]
        [RequirePermission("partners", "edit")]
        public IActionResult UpdatePartener(int partenerId)
        {
            OurParteners data = partners.GetById(partenerId);
            return View(data);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Moderator")]
        [RequirePermission("partners", "edit")]
        public async Task<IActionResult> UpdatePartener(OurParteners partenerData)
        {
            if (ModelState.IsValid == true)
            {
                partners.Update(partenerData);
                partners.Save();
                cache.Remove(AqarController.PartnersCacheKey);
                await PublishPartnerAsync(partenerData);
                return RedirectToAction("AllParteners");
            }
            else
            {
                return View(partenerData);
            }
        }
        [Authorize(Roles = "Admin,Moderator")]
        [RequirePermission("partners", "delete")]
        public IActionResult PartenerConfirmDelete(int PartenerId)
        {
            OurParteners data = partners.GetById(PartenerId);
            return View("PartenerConfirmDelete", data);
        }
        [Authorize(Roles = "Admin,Moderator")]
        [RequirePermission("partners", "delete")]
        public async Task<IActionResult> DeletePartener(int PartenerId)
        {
            var removed = partners.GetById(PartenerId);
            if (removed == null) return NotFound();
            partners.Delete(PartenerId);
            partners.Save();
            cache.Remove(AqarController.PartnersCacheKey);
            var result = await crmMirror.DeleteAsync(
                "partners",
                removed.Id,
                removed.CompanyName ?? removed.Name ?? string.Empty);
            if (result.Warning is not null) TempData["CrmMirrorWarning"] = result.Warning;
            return RedirectToAction("AllParteners");
        }

        // **********************************     FeedBack  ********************************
        [Authorize(Roles = "Admin,Moderator")]
        public async Task<IActionResult> AllFeedBacks(int page = 1, int pageSize = 10)
        {
            pageSize = Math.Clamp(pageSize, 5, 50);
            var query = context.FeedBacks
                .AsNoTracking()
                .OrderByDescending(item => item.Id);

            int totalItems = await query.CountAsync();
            int totalPages = (int)Math.Ceiling(totalItems / (double)pageSize);
            if (page < 1) page = 1;
            if (page > totalPages) page = totalPages;
            if (totalPages == 0) page = 1;

            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalItems = totalItems;

            return View(await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync());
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
        public async Task<IActionResult> navigation()
        {
            // Maps can also be created straight in the CRM/mobile app rather than through
            // this dashboard's own form, so the local SQL table alone does not show
            // everything that is actually visible in the app. Surface those separately
            // since they are not editable through the local SaveSadatMap/DeleteSadatMap
            // actions (those only know about local integer ids).
            var dashboardCatalog = await crmCatalogService.GetDashboardCatalogAsync(HttpContext.RequestAborted);
            ViewBag.CrmSadatMaps = (dashboardCatalog?.Maps ?? new List<CrmMap>())
                .OrderBy(item => item.Order)
                .ThenBy(item => item.Name)
                .ToList();

            ViewBag.Types = GetCachedEntities(AqarController.TypesCacheKey, types.GetAll);
            ViewBag.offerTypes = GetCachedEntities(AqarController.OfferTypesCacheKey, offertype.GetAll);
            ViewBag.States = GetCachedEntities(AqarController.StatesCacheKey, states.GetAll);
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
        [RequirePermission("targets", "add")]
        public async Task<IActionResult> AddTarget(AqarTarget target)
        {
            if (!string.IsNullOrWhiteSpace(target.Name))
            {
                target.Name = target.Name.Trim();
                context.AqarTargets.Add(target);
                await context.SaveChangesAsync(HttpContext.RequestAborted);
                ClearLookupCache();
                // Saved locally first, then published so the app and the CRM see it too.
                await PublishLookupAsync("targets", target.Id, target.Name, target.DisplayOrder);
            }

            return RedirectToAction("navigation");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Moderator")]
        [RequirePermission("targets", "edit")]
        public async Task<IActionResult> UpdateTarget(AqarTarget target)
        {
            var existing = await context.AqarTargets.FirstOrDefaultAsync(
                item => item.Id == target.Id && !item.SoftDelete,
                HttpContext.RequestAborted);
            if (existing == null) return NotFound();

            existing.Name = target.Name.Trim();
            existing.DisplayOrder = target.DisplayOrder;
            await context.SaveChangesAsync(HttpContext.RequestAborted);
            ClearLookupCache();
            await PublishLookupAsync("targets", existing.Id, existing.Name, existing.DisplayOrder);
            return RedirectToAction("navigation");
        }

        [Authorize(Roles = "Admin,Moderator")]
        [RequirePermission("targets", "delete")]
        public async Task<IActionResult> DeleteTarget(int id)
        {
            var target = await context.AqarTargets.FirstOrDefaultAsync(
                item => item.Id == id,
                HttpContext.RequestAborted);
            if (target == null) return NotFound();

            target.SoftDelete = true;
            await context.SaveChangesAsync(HttpContext.RequestAborted);
            ClearLookupCache();
            await PublishLookupDeleteAsync("targets", target.Id, target.Name);
            return RedirectToAction("navigation");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Moderator")]
        [RequirePermission("regions", "add")]
        public async Task<IActionResult> AddRegion(AqarRegion region)
        {
            if (!string.IsNullOrWhiteSpace(region.Name))
            {
                region.Name = region.Name.Trim();
                context.AqarRegions.Add(region);
                await context.SaveChangesAsync(HttpContext.RequestAborted);
                ClearLookupCache();
                await PublishLookupAsync("regions", region.Id, region.Name, region.DisplayOrder);
            }

            return RedirectToAction("navigation");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Moderator")]
        [RequirePermission("regions", "edit")]
        public async Task<IActionResult> UpdateRegion(AqarRegion region)
        {
            var existing = await context.AqarRegions.FirstOrDefaultAsync(
                item => item.Id == region.Id && !item.SoftDelete,
                HttpContext.RequestAborted);
            if (existing == null) return NotFound();

            existing.Name = region.Name.Trim();
            existing.DisplayOrder = region.DisplayOrder;
            await context.SaveChangesAsync(HttpContext.RequestAborted);
            ClearLookupCache();
            await PublishLookupAsync("regions", existing.Id, existing.Name, existing.DisplayOrder);
            return RedirectToAction("navigation");
        }

        [Authorize(Roles = "Admin,Moderator")]
        [RequirePermission("regions", "delete")]
        public async Task<IActionResult> DeleteRegion(int id)
        {
            var region = await context.AqarRegions.FirstOrDefaultAsync(
                item => item.Id == id,
                HttpContext.RequestAborted);
            if (region == null) return NotFound();

            region.SoftDelete = true;
            await context.SaveChangesAsync(HttpContext.RequestAborted);
            ClearLookupCache();
            await PublishLookupDeleteAsync("regions", region.Id, region.Name);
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
        [RequirePermission("types", "add")]
        public async Task<IActionResult> AddType(TypesOfAqar TypeData)
        {
            if (ModelState.IsValid==true)
            {
                types.Add(TypeData);
                types.Save();
                cache.Remove(AqarController.TypesCacheKey);
                await PublishLookupAsync("types", TypeData.Id, TypeData.Name, 0);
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
        [RequirePermission("types", "edit")]
        public async Task<IActionResult> UpdateType(TypesOfAqar Typedata)
        {
            if (ModelState.IsValid == true)
            {
                types.Update(Typedata);
                types.Save();
                cache.Remove(AqarController.TypesCacheKey);
                await PublishLookupAsync("types", Typedata.Id, Typedata.Name, 0);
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
        [RequirePermission("types", "delete")]
        public async Task<IActionResult> DeleteType(int Id)
        {
            // Read before deleting: the name is what matches the Firestore document when
            // this row was never stamped with a webId.
            var removedName = types.GetAll().FirstOrDefault(item => item.Id == Id)?.Name ?? string.Empty;
            types.Delete(Id);
            types.Save();
            cache.Remove(AqarController.TypesCacheKey);
            await PublishLookupDeleteAsync("types", Id, removedName);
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
        public async Task<IActionResult> AddOfferType(OfferType offerTypeData)
        {
            if (ModelState.IsValid == true)
            {
                offertype.Add(offerTypeData);
                offertype.Save();
                cache.Remove(AqarController.OfferTypesCacheKey);
                // "OfferType" here (بيع/إيجار) is the same concept the CRM/app call
                // "targets" — the same resource key SharedLookups already reads/writes.
                await PublishLookupAsync("targets", offerTypeData.Id, offerTypeData.Name, 0);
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
        public async Task<IActionResult> UpdateOfferType(OfferType offerTypeData)
        {
            if (ModelState.IsValid == true)
            {
                offertype.Update(offerTypeData);
                offertype.Save();
                cache.Remove(AqarController.OfferTypesCacheKey);
                await PublishLookupAsync("targets", offerTypeData.Id, offerTypeData.Name, 0);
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
        public async Task<IActionResult> DeleteOfferType(int Id)
        {
            var removedName = offertype.GetAll().FirstOrDefault(item => item.Id == Id)?.Name ?? string.Empty;
            offertype.Delete(Id);
            offertype.Save();
            cache.Remove(AqarController.OfferTypesCacheKey);
            await PublishLookupDeleteAsync("targets", Id, removedName);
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
        public async Task<IActionResult> AddState(States StateData)
        {
            if (ModelState.IsValid == true)
            {
                states.Add(StateData);
                states.Save();
                cache.Remove(AqarController.StatesCacheKey);
                // "State" here is the same concept the CRM/app call "statuses" — the same
                // resource key the newer SharedLookups screen already reads and writes.
                await PublishLookupAsync("statuses", StateData.Id, StateData.Name, 0);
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
        public async Task<IActionResult> UpdateState(States StateData)
        {
            if (ModelState.IsValid == true)
            {
                states.Update(StateData);
                states.Save();
                cache.Remove(AqarController.StatesCacheKey);
                await PublishLookupAsync("statuses", StateData.Id, StateData.Name, 0);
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
        public async Task<IActionResult> DeleteState(int Id)
        {
            var removedName = states.GetAll().FirstOrDefault(item => item.Id == Id)?.Name ?? string.Empty;
            states.Delete(Id);
            states.Save();
            cache.Remove(AqarController.StatesCacheKey);
            await PublishLookupDeleteAsync("statuses", Id, removedName);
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
        public async Task<IActionResult> AllMarketingRequest(int page = 1, int pageSize = 10)
        {
            pageSize = Math.Clamp(pageSize, 5, 50);
            var query = context.Marketing
                .AsNoTracking()
                .Include(item => item.ApplicationIdentityUsers)
                .Where(item => !item.softDelete)
                .OrderByDescending(item => item.CreatedAt)
                .ThenByDescending(item => item.Id);

            int totalItems = await query.CountAsync();
            int totalPages = (int)Math.Ceiling(totalItems / (double)pageSize);
            if (page < 1) page = 1;
            if (page > totalPages) page = totalPages;
            if (totalPages == 0) page = 1;

            var requests = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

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
        public async Task<IActionResult> UpdateStateOfMarketingRequest(int Id, string NewState)
        {
            var request = await context.Marketing.FirstOrDefaultAsync(
                item => item.Id == Id && !item.softDelete,
                HttpContext.RequestAborted);
            if (request == null) return NotFound();

            request.Action = string.IsNullOrWhiteSpace(NewState) ? request.Action : NewState.Trim();
            request.UpdatedAt = DateTime.Now;
            await context.SaveChangesAsync(HttpContext.RequestAborted);
            return RedirectToAction("AllMarketingRequest");
        }

        //******************************** Purchase Requests *************************
        [Authorize(Roles = "Admin,Moderator")]
        public async Task<IActionResult> AllPurchaseRequests(int page = 1, int pageSize = 10, string status = "All")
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

            int totalItems = await query.CountAsync();
            int totalPages = (int)Math.Ceiling(totalItems / (double)pageSize);
            if (page < 1) page = 1;
            if (page > totalPages) page = totalPages;
            if (totalPages == 0) page = 1;

            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalItems = totalItems;
            ViewBag.SelectedStatus = status;

            return View(await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Moderator")]
        public async Task<IActionResult> UpdatePurchaseRequest(int id, string status, bool isVisible, string? adminNote)
        {
            var request = await context.PurchaseRequests.FirstOrDefaultAsync(
                item => item.Id == id && !item.SoftDelete,
                HttpContext.RequestAborted);
            if (request == null) return NotFound();

            request.Status = string.IsNullOrWhiteSpace(status) ? request.Status : status.Trim();
            request.IsVisible = isVisible;
            request.AdminNote = adminNote;
            request.UpdatedAt = DateTime.Now;
            await context.SaveChangesAsync(HttpContext.RequestAborted);

            return RedirectToAction("AllPurchaseRequests");
        }

        [Authorize(Roles = "Admin,Moderator")]
        public async Task<IActionResult> SoftDeletePurchaseRequest(int id)
        {
            var request = await context.PurchaseRequests.FirstOrDefaultAsync(
                item => item.Id == id,
                HttpContext.RequestAborted);
            if (request == null) return NotFound();

            request.SoftDelete = true;
            request.UpdatedAt = DateTime.Now;
            await context.SaveChangesAsync(HttpContext.RequestAborted);
            return RedirectToAction("AllPurchaseRequests");
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> HardDeletePurchaseRequest(int id)
        {
            var request = await context.PurchaseRequests.FirstOrDefaultAsync(
                item => item.Id == id,
                HttpContext.RequestAborted);
            if (request == null) return NotFound();

            context.PurchaseRequests.Remove(request);
            await context.SaveChangesAsync(HttpContext.RequestAborted);
            return RedirectToAction("AllPurchaseRequests");
        }

        //******************************** Slider *************************
        // Superseded by SharedContentHub, which shows the same slides live from the CRM
        // instead of this screen's local-SQL-only snapshot. Kept as a redirect (not
        // removed outright) so any bookmarked or externally linked /Dashboard/AdSlides
        // URL still lands somewhere correct rather than 404ing.
        [Authorize(Roles = "Admin,Moderator")]
        [RequirePermission("adSlides", "view")]
        public IActionResult AdSlides()
        {
            return RedirectToAction(nameof(SharedContentHub), "Dashboard", null, "slides");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Moderator")]
        public async Task<IActionResult> SaveAdSlide(AdSlide slide, IFormFile? imageFile)
        {
            if (!await CanAsync("adSlides", slide.Id == 0 ? "add" : "edit")) return Forbid();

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

            AdSlide savedSlide;
            if (slide.Id == 0)
            {
                slide.CreatedAt = DateTime.Now;
                context.AdSlides.Add(slide);
                savedSlide = slide;
            }
            else
            {
                var existing = await context.AdSlides.FirstOrDefaultAsync(
                    item => item.Id == slide.Id && !item.SoftDelete,
                    HttpContext.RequestAborted);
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
                savedSlide = existing;
            }

            await context.SaveChangesAsync(HttpContext.RequestAborted);
            await PublishSlideAsync(savedSlide);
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

            SadatMap savedMap;
            if (map.Id == 0)
            {
                map.RegionName = map.RegionName.Trim();
                map.CreatedAt = DateTime.Now;
                context.SadatMaps.Add(map);
                savedMap = map;
            }
            else
            {
                var existing = await context.SadatMaps.FirstOrDefaultAsync(
                    item => item.Id == map.Id && !item.SoftDelete,
                    HttpContext.RequestAborted);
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
                savedMap = existing;
            }

            await context.SaveChangesAsync(HttpContext.RequestAborted);
            // savedMap already carries the values just persisted, so no need to re-query
            // the row that was just written.
            await PublishMapAsync(savedMap);
            return RedirectToAction("navigation");
        }

        [Authorize(Roles = "Admin,Moderator")]
        public async Task<IActionResult> DeleteSadatMap(int id)
        {
            var map = await context.SadatMaps.FirstOrDefaultAsync(
                item => item.Id == id,
                HttpContext.RequestAborted);
            if (map == null) return NotFound();

            map.SoftDelete = true;
            map.UpdatedAt = DateTime.Now;
            await context.SaveChangesAsync(HttpContext.RequestAborted);
            var result = await crmMirror.DeleteAsync("sadatMaps", map.Id, map.RegionName);
            if (result.Warning is not null) TempData["CrmMirrorWarning"] = result.Warning;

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
        public async Task<IActionResult> DeleteAdSlide(int id)
        {
            if (!await CanAsync("adSlides", "delete")) return Forbid();
            var slide = await context.AdSlides.FirstOrDefaultAsync(
                item => item.Id == id,
                HttpContext.RequestAborted);
            if (slide == null) return NotFound();

            slide.SoftDelete = true;
            slide.UpdatedAt = DateTime.Now;
            await context.SaveChangesAsync(HttpContext.RequestAborted);
            var result = await crmMirror.DeleteAsync("slides", slide.Id, slide.Title);
            if (result.Warning is not null) TempData["CrmMirrorWarning"] = result.Warning;
            return RedirectToAction("AdSlides");
        }

        //******************************** Permissions *************************
        [Authorize(Roles = "Admin")]
        [RequirePermission("users", "view")]
        public async Task<IActionResult> UserPermissions(string? userId)
        {
            var users = await userManager.Users
                .AsNoTracking()
                .OrderBy(item => item.UserName)
                .Select(item => new { item.Id, item.UserName, item.Email, item.PermissionsJson })
                .ToListAsync();

            ViewBag.Users = users;

            // Mobile app accounts (Firestore) live in a separate store from AspNetUsers,
            // so they never showed up on this page at all. Read-only: editing an app
            // account's role/permissions stays in the CRM, which already owns that screen.
            var (appUsers, appUsersWarning) = await crmMirror.GetAppUsersAsync(HttpContext.RequestAborted);
            ViewBag.AppUsers = appUsers;
            ViewBag.AppUsersWarning = appUsersWarning;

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
        [RequirePermission("users", "edit")]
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

            // NormalizeGrant applies the same rule the app's own screen uses: any write
            // action implies view, and clearing view clears the module. Saving the raw
            // checkboxes would otherwise allow "may edit but may not see".
            user.PermissionsJson = AppPermissions.Serialize(AppPermissions.NormalizeGrant(permissions));
            await userManager.UpdateAsync(user);
            return RedirectToAction("UserPermissions", new { userId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Moderator")]
        public async Task<IActionResult> UpdateAqarRank(int id, int typeRank, int targetRank, int regionRank, bool isFeatured)
        {
            var entity = await context.Aqars.FirstOrDefaultAsync(
                item => item.Id == id && !item.SoftDelete,
                HttpContext.RequestAborted);
            if (entity == null) return NotFound();

            entity.IsFeatured = isFeatured;

            await ReorderAqarsInGroupAsync(
                context.Aqars.Where(item => !item.SoftDelete && item.OfferType == entity.OfferType),
                id,
                Math.Max(1, targetRank),
                item => item.TargetRank,
                (item, rank) => item.TargetRank = rank,
                HttpContext.RequestAborted);

            await ReorderAqarsInGroupAsync(
                context.Aqars.Where(item => !item.SoftDelete && item.Type == entity.Type),
                id,
                Math.Max(1, typeRank),
                item => item.TypeRank,
                (item, rank) => item.TypeRank = rank,
                HttpContext.RequestAborted);

            await ReorderAqarsInGroupAsync(
                context.Aqars.Where(item => !item.SoftDelete && item.Region == entity.Region),
                id,
                Math.Max(1, regionRank),
                item => item.RegionRank,
                (item, rank) => item.RegionRank = rank,
                HttpContext.RequestAborted);

            await context.SaveChangesAsync(HttpContext.RequestAborted);
            return RedirectToAction("AllAqars", "Aqar");
        }

        private static async Task ReorderAqarsInGroupAsync(
            IQueryable<Aqar> groupQuery,
            int movedAqarId,
            int requestedRank,
            Func<Aqar, int> getRank,
            Action<Aqar, int> setRank,
            CancellationToken cancellationToken)
        {
            var fetched = await groupQuery.ToListAsync(cancellationToken);
            var orderedGroup = fetched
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
            return View(await GetStatisticsAsync());
        }

        [HttpGet]
        [Authorize(Roles = "Admin,Moderator")]
        public async Task<IActionResult> StatisticsReport()
        {
            return View(await GetStatisticsAsync());
        }

        [HttpGet]
        [Authorize(Roles = "Admin,Moderator")]
        public async Task<IActionResult> ExportStatisticsCsv()
        {
            var model = await GetStatisticsAsync();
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

        /// <summary>
        /// Ten grouped queries back this page, and three actions render it. Holding the
        /// result briefly keeps a dashboard refresh from re-running the whole set.
        ///
        /// The eight property-based stats are CRM-first (see BuildStatisticsAsync), so a
        /// property created or edited from the CRM or the app counts here within this
        /// window, not only ones saved through this site. The two request counts are
        /// still local-SQL-only — that table is frozen, not delayed, since new
        /// submissions post straight to the CRM (see BuildStatisticsAsync for why).
        /// </summary>
        private Task<DashboardStatisticsViewModel> GetStatisticsAsync() =>
            cache.GetOrCreateAsync("dashboard:statistics", entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(5);
                return BuildStatisticsAsync();
            })!;

        private async Task<DashboardStatisticsViewModel> BuildStatisticsAsync()
        {
            // CRM-first, same as AllAqars/SharedLookups: GetDashboardCatalogAsync is the
            // trusted, unfiltered snapshot (hidden and channel-disabled rows included),
            // so a property created or edited from the CRM or the app is counted here
            // too, not just ones saved through this site. Falls back to local SQL only
            // when the CRM is unreachable, so the page still renders during an outage —
            // that fallback is genuinely local-only data, not a second source of truth.
            var catalog = await crmCatalogService.GetDashboardCatalogAsync();
            var aqars = catalog?.ToAqars();
            if (aqars is null)
            {
                aqars = await context.Aqars.AsNoTracking().Where(item => !item.SoftDelete).ToListAsync();
            }

            var model = new DashboardStatisticsViewModel
            {
                TotalAqars = aqars.Count,
                FeaturedAqars = aqars.Count(item => item.IsFeatured),
                // Unlike the property stats above, these two still read local SQL: no
                // new row has been written to either table since the public submission
                // flow started posting straight to the CRM (see the Marketing and
                // PurchaseRequest actions) — the table is frozen, not merely delayed, so
                // a cache change cannot fix it. Reflecting live CRM totals here would
                // need a new CRM-side count endpoint, out of scope for a latency pass.
                PurchaseRequests = await context.PurchaseRequests.AsNoTracking().CountAsync(item => !item.SoftDelete),
                MarketingRequests = await context.Marketing.AsNoTracking().CountAsync(item => !item.softDelete)
            };

            model.ByType = aqars
                .GroupBy(item => item.TypesOfAqar != null ? item.TypesOfAqar.Name : "غير محدد")
                .Select(group => new DashboardStatRow { Name = group.Key, Count = group.Count() })
                .OrderByDescending(item => item.Count)
                .ToList();

            model.ByOfferType = aqars
                .GroupBy(item => item.offerType != null ? item.offerType.Name : "غير محدد")
                .Select(group => new DashboardStatRow { Name = group.Key, Count = group.Count() })
                .OrderByDescending(item => item.Count)
                .ToList();

            model.ByTarget = aqars
                .GroupBy(item => string.IsNullOrWhiteSpace(item.Target) ? "غير محدد" : item.Target)
                .Select(group => new DashboardStatRow { Name = group.Key, Count = group.Count() })
                .OrderByDescending(item => item.Count)
                .ToList();

            model.ByRegion = aqars
                .GroupBy(item => string.IsNullOrWhiteSpace(item.Region) ? "غير محدد" : item.Region)
                .Select(group => new DashboardStatRow { Name = group.Key, Count = group.Count() })
                .OrderByDescending(item => item.Count)
                .ToList();

            model.ByAreaRange = aqars
                .GroupBy(item => item.Area < 100 ? "أقل من 100 م" :
                                 item.Area < 200 ? "100 - 199 م" :
                                 item.Area < 300 ? "200 - 299 م" :
                                 item.Area < 500 ? "300 - 499 م" : "500 م فأكثر")
                .Select(group => new DashboardStatRow { Name = group.Key, Count = group.Count() })
                .ToList();

            model.ByPriceRange = aqars
                .GroupBy(item => item.Price < 500000 ? "أقل من 500 ألف" :
                                 item.Price < 1000000 ? "500 ألف - أقل من مليون" :
                                 item.Price < 2000000 ? "مليون - أقل من 2 مليون" :
                                 item.Price < 5000000 ? "2 مليون - أقل من 5 مليون" : "5 مليون فأكثر")
                .Select(group => new DashboardStatRow { Name = group.Key, Count = group.Count() })
                .ToList();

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

        /// <summary>
        /// Publishes a lookup edit to the CRM, which writes it into Firestore where the
        /// mobile app and the CRM's own dashboard read it. The local row is already saved
        /// by the time this runs, so a failure here is reported rather than thrown: the
        /// operator keeps their change and is told it has not been shared yet.
        /// </summary>
        private async Task PublishLookupAsync(string resource, int webId, string name, int order)
        {
            // isActive/publishToApp/publishToWeb are deliberately omitted: this legacy
            // save path has no UI for any of them (see SharedLookups for the screen that
            // does), and used to hardcode all three to true on every save, silently
            // reactivating or re-publishing-everywhere something an operator had turned
            // off through that screen the moment this old form touched the same row. The
            // CRM's partial-update schema leaves omitted fields untouched on an existing
            // row; a brand-new one still gets sensible defaults from that schema's
            // create-path.
            var result = await crmMirror.UpsertAsync(resource, webId, new
            {
                name,
                order
            });

            if (result.Warning is not null) TempData["CrmMirrorWarning"] = result.Warning;
        }

        private async Task PublishLookupDeleteAsync(string resource, int webId, string name)
        {
            var result = await crmMirror.DeleteAsync(resource, webId, name);
            if (result.Warning is not null) TempData["CrmMirrorWarning"] = result.Warning;
        }

        private async Task PublishPartnerAsync(OurParteners partner)
        {
            var companyName = string.IsNullOrWhiteSpace(partner.CompanyName)
                ? partner.Name?.Trim() ?? string.Empty
                : partner.CompanyName.Trim();
            // publishToApp/publishToWeb omitted — see PublishLookupAsync for why.
            var result = await crmMirror.UpsertAsync("partners", partner.Id, new
            {
                name = partner.Name?.Trim() ?? companyName,
                companyName,
                contactPerson = partner.Name?.Trim() ?? string.Empty,
                phone = partner.Phone > 0 ? partner.Phone.ToString() : string.Empty,
                notes = partner.CompanyDescription ?? string.Empty,
                kind = "owner",
                isActive = !partner.delete
            });
            if (result.Warning is not null) TempData["CrmMirrorWarning"] = result.Warning;
        }

        private async Task PublishSlideAsync(AdSlide slide)
        {
            // publishToApp/publishToWeb omitted — see PublishLookupAsync for why.
            var result = await crmMirror.UpsertAsync("slides", slide.Id, new
            {
                title = slide.Title.Trim(),
                description = slide.Subtitle ?? string.Empty,
                imageUrl = AbsoluteDashboardUrl(slide.ImageUrl),
                order = Math.Max(0, slide.DisplayOrder),
                isActive = slide.IsActive && !slide.SoftDelete,
                placement = "main",
                targetType = string.IsNullOrWhiteSpace(slide.LinkUrl) ? "none" : "url",
                targetUrl = slide.LinkUrl ?? string.Empty
            });
            if (result.Warning is not null) TempData["CrmMirrorWarning"] = result.Warning;
        }

        private async Task PublishMapAsync(SadatMap map)
        {
            // publishToApp/publishToWeb omitted — see PublishLookupAsync for why.
            var result = await crmMirror.UpsertAsync("sadatMaps", map.Id, new
            {
                name = map.RegionName.Trim(),
                fileName = string.IsNullOrWhiteSpace(map.OriginalFileName)
                    ? Path.GetFileName(map.FilePath)
                    : map.OriginalFileName,
                fileUrl = AbsoluteDashboardUrl(map.FilePath),
                fileSizeBytes = Math.Max(0, map.FileSize),
                isVisible = map.IsActive && !map.SoftDelete,
                order = Math.Max(0, map.DisplayOrder)
            });
            if (result.Warning is not null) TempData["CrmMirrorWarning"] = result.Warning;
        }

        private string AbsoluteDashboardUrl(string value)
        {
            if (Uri.TryCreate(value, UriKind.Absolute, out var absolute)) return absolute.ToString();
            var path = value.Replace('\\', '/').TrimStart('/');
            return $"{Request.Scheme}://{Request.Host}{Request.PathBase}/{path}";
        }

        private async Task<bool> CanAsync(string module, string action)
        {
            if (User.IsInRole("Admin")) return true;
            var user = await userManager.GetUserAsync(User);
            if (user is null) return false;
            var stored = AppPermissions.Parse(user.PermissionsJson);
            var effective = AppPermissions.CountGranted(stored) == 0
                ? AppPermissions.ForRole(AppPermissions.RoleModerator)
                : stored;
            return AppPermissions.Allows(AppPermissions.RoleModerator, effective, module, action);
        }

        [HttpGet]
        public async Task<IActionResult> SharedLookups()
        {
            if (!await CanAsync("dashboard", "view")) return Forbid();
            var catalog = await crmCatalogService.GetDashboardCatalogAsync(HttpContext.RequestAborted);
            if (catalog is null)
            {
                TempData["ErrorMessage"] = "تعذر تحميل البيانات المشتركة من CRM.";
                return RedirectToAction("navigation");
            }

            return View(new SharedLookupsViewModel
            {
                Sections =
                [
                    SharedSection("types", "أنواع العقارات", catalog.Types),
                    SharedSection("regions", "المناطق", catalog.Regions),
                    SharedSection("targets", "الأهداف (بيع / إيجار)", catalog.Targets),
                    SharedSection("statuses", "الحالات", catalog.Statuses),
                    SharedSection("partners", "الشركاء والملاك", catalog.Partners),
                    SharedSection("categories", "فئات التوريدات", catalog.Categories),
                    SharedSection("units", "وحدات القياس", catalog.Units)
                ]
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveSharedLookup(
            string resource,
            string? sharedId,
            string name,
            int order,
            bool isActive,
            bool publishToApp,
            bool publishToWeb)
        {
            if (!SharedLookupResources.Contains(resource)) return BadRequest("Unsupported shared lookup");
            var action = string.IsNullOrWhiteSpace(sharedId) ? "add" : "edit";
            if (!await CanAsync(SharedPermissionModule(resource), action)) return Forbid();
            if (string.IsNullOrWhiteSpace(name))
            {
                TempData["ErrorMessage"] = "أدخل اسم العنصر.";
                return RedirectToAction(nameof(SharedLookups), "Dashboard", null, resource);
            }

            var payload = SharedLookupPayload(
                resource,
                name.Trim(),
                Math.Max(0, order),
                isActive,
                publishToApp,
                publishToWeb);
            var result = string.IsNullOrWhiteSpace(sharedId)
                ? await crmMirror.CreateSharedAsync(resource, payload, HttpContext.RequestAborted)
                : await crmMirror.UpsertSharedAsync(resource, sharedId, payload, HttpContext.RequestAborted);
            TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] =
                result.Succeeded
                    ? "تم حفظ العنصر في CRM والويب والموبايل."
                    : result.Warning ?? "تعذر حفظ العنصر المشترك.";
            return RedirectToAction(nameof(SharedLookups), "Dashboard", null, resource);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteSharedLookup(
            string resource,
            string sharedId,
            string? replacementSharedId,
            string? newReplacementName)
        {
            if (!SharedLookupResources.Contains(resource)) return BadRequest("Unsupported shared lookup");
            if (!await CanAsync(SharedPermissionModule(resource), "delete")) return Forbid();

            object data;
            if (!string.IsNullOrWhiteSpace(replacementSharedId))
            {
                data = new { replacementSharedId };
            }
            else if (!string.IsNullOrWhiteSpace(newReplacementName))
            {
                data = new
                {
                    replacement = SharedLookupPayload(
                        resource,
                        newReplacementName.Trim(),
                        0,
                        true,
                        true,
                        true)
                };
            }
            else
            {
                data = new { };
            }

            var result = await crmMirror.DeleteSharedAsync(
                resource,
                sharedId,
                data,
                HttpContext.RequestAborted);
            TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] =
                result.Succeeded
                    ? "تم حذف العنصر وتحديث جميع الارتباطات في CRM والويب والموبايل."
                    : result.Warning ?? "العنصر مرتبط ببيانات أخرى؛ اختر بديلاً أو أدخل اسم بديل جديد.";
            return RedirectToAction(nameof(SharedLookups), "Dashboard", null, resource);
        }

        private static readonly HashSet<string> SharedLookupResources =
            new(StringComparer.OrdinalIgnoreCase)
            {
                "types", "regions", "targets", "statuses", "partners", "categories", "units"
            };

        private static SharedLookupSectionViewModel SharedSection(
            string resource,
            string label,
            IEnumerable<CrmLookup>? items) =>
            new()
            {
                Resource = resource,
                Label = label,
                Items = (items ?? Enumerable.Empty<CrmLookup>())
                    .OrderBy(item => item.Order)
                    .ThenBy(item => item.Name)
                    .ToList()
            };

        private static string SharedPermissionModule(string resource) => resource switch
        {
            "statuses" => "targets",
            _ => resource
        };

        private static object SharedLookupPayload(
            string resource,
            string name,
            int order,
            bool isActive,
            bool publishToApp,
            bool publishToWeb) => resource switch
        {
            "partners" => new
            {
                name,
                companyName = name,
                contactPerson = "",
                phone = "",
                email = "",
                notes = "",
                kind = "owner",
                logoUrl = "",
                isActive,
                order,
                publishToApp,
                publishToWeb
            },
            "types" => new { name, slug = "", isActive, order, publishToApp, publishToWeb },
            "regions" => new { name, city = "مدينة السادات", isActive, order, publishToApp, publishToWeb },
            "targets" => new { name, label = name, isActive, order, publishToApp, publishToWeb },
            "statuses" => new { name, colorCode = "#2563EB", isActive, order, publishToApp, publishToWeb },
            "units" => new { name, categoryIds = Array.Empty<string>(), isActive, order, publishToApp, publishToWeb },
            _ => new { name, isActive, order, publishToApp, publishToWeb }
        };

        // Both of these used to define a list of their own — ten features that only
        // partly overlapped the mobile app's fifteen. A grant made in the CRM for, say,
        // supplies or booking requests had nowhere to land here. They now delegate to
        // AppPermissions so the site, the app and the CRM all describe the same grid.
        [HttpGet]
        public async Task<IActionResult> SharedContentHub()
        {
            if (!await CanAsync("dashboard", "view")) return Forbid();
            var catalogTask = crmCatalogService.GetDashboardCatalogAsync(HttpContext.RequestAborted);
            var broadcastsTask = crmBroadcastService.GetAsync(HttpContext.RequestAborted);
            await Task.WhenAll(catalogTask, broadcastsTask);
            var catalog = await catalogTask;
            var broadcasts = await broadcastsTask;
            if (catalog is null)
            {
                TempData["ErrorMessage"] = "تعذر تحميل المحتوى المشترك من CRM.";
                return RedirectToAction("Index");
            }
            return View(new SharedContentHubViewModel
            {
                Slides = (catalog.Slides ?? new List<CrmSlide>()).OrderBy(item => item.Order).ToList(),
                Offers = (catalog.Offers ?? new List<CrmSlide>()).OrderBy(item => item.Order).ToList(),
                Maps = (catalog.Maps ?? new List<CrmMap>()).OrderBy(item => item.Order).ToList(),
                Supplies = (catalog.Supplies ?? new List<CrmSupply>()).OrderBy(item => item.Order).ToList(),
                Categories = (catalog.Categories ?? new List<CrmLookup>()).OrderBy(item => item.Order).ToList(),
                Units = (catalog.Units ?? new List<CrmLookup>()).OrderBy(item => item.Order).ToList(),
                Settings = catalog.Settings ?? new CrmPublicSettings(),
                Broadcasts = broadcasts.Items
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveSharedBroadcast(
            string title,
            string body,
            string targetAudience,
            string? recipientUserId,
            string? route,
            List<IFormFile>? mediaFiles)
        {
            if (!await CanAsync("dashboard", "add")) return Forbid();
            var audience = targetAudience is "users" or "admins" or "direct_user" ? targetAudience : "all";
            if (audience == "direct_user" && string.IsNullOrWhiteSpace(recipientUserId))
            {
                TempData["ErrorMessage"] = "اكتب معرّف العميل عند اختيار عميل محدد.";
                return RedirectToAction(nameof(SharedContentHub), "Dashboard", null, "broadcasts");
            }

            // Each file uploads to the CRM independently, so they go out concurrently
            // instead of one at a time — a broadcast with several attachments used to
            // take one sequential CRM round trip per file.
            var files = (mediaFiles ?? new List<IFormFile>()).Where(file => file.Length > 0).Take(20).ToList();
            var uploadResults = await Task.WhenAll(files.Select(file =>
                crmBroadcastService.UploadAsync(file, HttpContext.RequestAborted)));

            var failedIndex = Array.FindIndex(uploadResults, result => result.Media is null);
            if (failedIndex >= 0)
            {
                TempData["ErrorMessage"] = uploadResults[failedIndex].Error ?? $"تعذر رفع {files[failedIndex].FileName}.";
                return RedirectToAction(nameof(SharedContentHub), "Dashboard", null, "broadcasts");
            }

            var media = uploadResults.Select(result => result.Media!).ToList();

            var result = await crmBroadcastService.SaveAsync(null, new
            {
                title = title.Trim(),
                body = body.Trim(),
                targetAudience = audience,
                recipientUserId = audience == "direct_user" ? recipientUserId?.Trim() ?? string.Empty : string.Empty,
                route = route?.Trim() ?? string.Empty,
                media
            }, HttpContext.RequestAborted);
            SetSharedResult(result, "تم حفظ الإعلان الجماعي وصوره وفيديوهاته في CRM والموبايل والويب.");
            return RedirectToAction(nameof(SharedContentHub), "Dashboard", null, "broadcasts");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteSharedBroadcast(string sharedId)
        {
            if (!await CanAsync("dashboard", "delete")) return Forbid();
            var result = await crmBroadcastService.DeleteAsync(sharedId, HttpContext.RequestAborted);
            SetSharedResult(result, "تم حذف الإعلان الجماعي من المصدر المشترك.");
            return RedirectToAction(nameof(SharedContentHub), "Dashboard", null, "broadcasts");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveSharedSlide(
            string resource,
            string? sharedId,
            string title,
            string? description,
            string? imageUrl,
            IFormFile? imageFile,
            int order,
            bool isActive,
            bool publishToApp,
            bool publishToWeb,
            string? placement)
        {
            if (resource is not ("slides" or "offers")) return BadRequest("Unsupported media resource");
            if (!await CanAsync("adSlides", string.IsNullOrWhiteSpace(sharedId) ? "add" : "edit")) return Forbid();

            // imageUrl carries the existing image when editing without picking a new
            // file (a hidden field in the edit form), so a save that doesn't touch the
            // picture never blanks it out.
            var resolvedImageUrl = imageUrl?.Trim() ?? string.Empty;
            if (imageFile != null && imageFile.Length > 0)
            {
                try
                {
                    resolvedImageUrl = AbsoluteDashboardUrl(await SaveDashboardImage(imageFile, "photos/slider"));
                }
                catch (InvalidOperationException ex)
                {
                    TempData["ErrorMessage"] = ex.Message;
                    return RedirectToAction(nameof(SharedContentHub), "Dashboard", null, resource);
                }
            }

            if (string.IsNullOrWhiteSpace(resolvedImageUrl))
            {
                TempData["ErrorMessage"] = "اختر صورة لهذا العنصر.";
                return RedirectToAction(nameof(SharedContentHub), "Dashboard", null, resource);
            }

            object payload = resource == "slides"
                ? new
                {
                    title = title.Trim(),
                    description = description?.Trim() ?? string.Empty,
                    imageUrl = resolvedImageUrl,
                    order = Math.Max(0, order),
                    isActive,
                    publishToApp,
                    publishToWeb,
                    placement = placement == "side" ? "side" : "main",
                    targetType = "none",
                    targetId = "",
                    targetUrl = ""
                }
                : new
                {
                    title = title.Trim(),
                    description = description?.Trim() ?? string.Empty,
                    imageUrl = resolvedImageUrl,
                    order = Math.Max(0, order),
                    isActive,
                    publishToApp,
                    publishToWeb
                };
            await SaveSharedContentResult(resource, sharedId, payload);
            return RedirectToAction(nameof(SharedContentHub), "Dashboard", null, resource);
        }

        /// <summary>
        /// Persists a full drag-and-drop reorder of a shared media list in one round trip
        /// from the client, then mirrors the new order to the CRM (it has no batch-reorder
        /// endpoint, so it's still one call per item). Each item's new order is independent
        /// of the others, so the calls go out concurrently over the shared HttpClient
        /// instead of one at a time — a reorder of N items used to take N sequential CRM
        /// round trips end to end. Bound from form data (not a JSON body) purely so the
        /// standard __RequestVerificationToken form field still covers it, matching every
        /// other POST on this page instead of needing header-based antiforgery configured
        /// separately. Returns JSON since it's called from the drag-and-drop script's
        /// fetch(), not a normal form submit.
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ReorderSharedContent(string resource, List<string> orderedIds)
        {
            if (resource is not ("slides" or "offers")) return BadRequest("Unsupported media resource");
            if (!await CanAsync("adSlides", "edit")) return Forbid();
            if (orderedIds is null || orderedIds.Count == 0) return BadRequest("No items to reorder");

            var results = await Task.WhenAll(orderedIds.Select((id, index) =>
                crmMirror.UpsertSharedAsync(
                    resource,
                    id,
                    new { order = index + 1 },
                    HttpContext.RequestAborted)));

            var failed = results.FirstOrDefault(result => !result.Succeeded);
            if (failed is not null)
            {
                return Json(new { succeeded = false, warning = failed.Warning });
            }

            return Json(new { succeeded = true });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveSharedMap(
            string? sharedId,
            string name,
            string fileName,
            string fileUrl,
            long fileSizeBytes,
            int order,
            bool isVisible,
            bool publishToApp,
            bool publishToWeb)
        {
            if (!await CanAsync("regions", string.IsNullOrWhiteSpace(sharedId) ? "add" : "edit")) return Forbid();
            await SaveSharedContentResult("sadatMaps", sharedId, new
            {
                name = name.Trim(),
                fileName = fileName.Trim(),
                fileUrl = fileUrl.Trim(),
                fileSizeBytes = Math.Max(0, fileSizeBytes),
                order = Math.Max(0, order),
                isVisible,
                publishToApp,
                publishToWeb
            });
            return RedirectToAction(nameof(SharedContentHub), "Dashboard", null, "maps");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveSharedSupply(
            string? sharedId,
            string name,
            string? description,
            string category,
            string unit,
            double price,
            string? image,
            int order,
            bool isVisible,
            bool publishToApp,
            bool publishToWeb)
        {
            if (!await CanAsync("supplies", string.IsNullOrWhiteSpace(sharedId) ? "add" : "edit")) return Forbid();
            await SaveSharedContentResult("supplies", sharedId, new
            {
                name = name.Trim(),
                description = description?.Trim() ?? string.Empty,
                category,
                unit,
                price = Math.Max(0, price),
                image = image?.Trim() ?? string.Empty,
                order = Math.Max(0, order),
                isVisible,
                publishToApp,
                publishToWeb
            });
            return RedirectToAction(nameof(SharedContentHub), "Dashboard", null, "supplies");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveSharedHomeSettings(
            string sharedId,
            string companyName,
            string? homeTitle,
            string? homeSubtitle,
            bool homeShowMainSlider,
            bool homeShowSideSlider,
            bool homeShowFeatured,
            bool homeShowOffers,
            bool homeShowCategories,
            bool homeShowSupplies,
            bool homeShowMaps,
            string homePropertyCardStyle,
            int homePropertyColumns,
            bool maintenanceModeApp,
            bool maintenanceModeWeb,
            bool allowNewRegistrations)
        {
            if (!await CanAsync("dashboard", "edit")) return Forbid();
            var result = await crmMirror.UpsertSharedAsync("settings", sharedId, new
            {
                companyName = companyName.Trim(),
                homeTitle = homeTitle?.Trim() ?? string.Empty,
                homeSubtitle = homeSubtitle?.Trim() ?? string.Empty,
                homeShowMainSlider,
                homeShowSideSlider,
                homeShowFeatured,
                homeShowOffers,
                homeShowCategories,
                homeShowSupplies,
                homeShowMaps,
                homePropertyCardStyle = homePropertyCardStyle == "list" ? "list" : "grid",
                homePropertyColumns = Math.Clamp(homePropertyColumns, 1, 4),
                maintenanceModeApp,
                maintenanceModeWeb,
                allowNewRegistrations
            }, HttpContext.RequestAborted);
            SetSharedResult(result, "تم تحديث إعدادات الصفحة الرئيسية في الويب والموبايل.");
            return RedirectToAction(nameof(SharedContentHub), "Dashboard", null, "settings");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteSharedContent(string resource, string sharedId)
        {
            var module = resource switch
            {
                "slides" or "offers" => "adSlides",
                "sadatMaps" => "regions",
                "supplies" => "supplies",
                _ => ""
            };
            if (string.IsNullOrEmpty(module)) return BadRequest("Unsupported media resource");
            if (!await CanAsync(module, "delete")) return Forbid();
            var result = await crmMirror.DeleteSharedAsync(
                resource,
                sharedId,
                new { },
                HttpContext.RequestAborted);
            SetSharedResult(result, "تم حذف العنصر من CRM والويب والموبايل.");
            var fragment = resource == "sadatMaps" ? "maps" : resource;
            return RedirectToAction(nameof(SharedContentHub), "Dashboard", null, fragment);
        }

        private async Task SaveSharedContentResult(string resource, string? sharedId, object payload)
        {
            var result = string.IsNullOrWhiteSpace(sharedId)
                ? await crmMirror.CreateSharedAsync(resource, payload, HttpContext.RequestAborted)
                : await crmMirror.UpsertSharedAsync(resource, sharedId, payload, HttpContext.RequestAborted);
            SetSharedResult(result, "تم حفظ التعديل في CRM والويب والموبايل.");
        }

        private void SetSharedResult(MirrorResult result, string success)
        {
            TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] =
                result.Succeeded ? success : result.Warning ?? "تعذر حفظ التعديل المشترك.";
        }

        private static Dictionary<string, Dictionary<string, bool>> BuildPermissions(string? json) =>
            AppPermissions.Parse(json);

        private static Dictionary<string, Dictionary<string, bool>> EmptyPermissions() =>
            AppPermissions.Empty();

    }

  
}
