using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using Mohandseto.Models;
using Mohandseto.Repository.AqarRepository;
using Mohandseto.Repository.AqarUserRepository;
using Mohandseto.Repository;
using Mohandseto.ViewModel;
using Mohandseto.Repository.EmailServiceRepository;
using Microsoft.VisualStudio.Web.CodeGenerators.Mvc.Templates.BlazorIdentity.Pages.Manage;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;
using Twilio;
using Twilio.Rest.Api.V2010.Account;
using Mohandseto.Repository.StateRepository;
using Mohandseto.Repository.TypesofAqarRepository;
using Mohandseto.Repository.OffertypeRepository;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Twilio.Types;
using Mohandseto.Repository.OurPartenersRepository;
using Mohandseto.Repository.MarketingRepository;
using System.Net;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Caching.Memory;
using Mohandseto.Services;


namespace Mohandseto.Controllers
{
    // Not rate-limited at the class level: this controller serves public property
    // browsing (GetAqarbyArea, Details, AqarRent, ...), and a shared per-visitor budget
    // applied to every read action throttles legitimate traffic, not abuse. The one
    // action worth protecting — offer submission — carries its own [EnableRateLimiting]
    // below instead.
    public class AqarController : Controller
    {
        private readonly IAqarRepository aqar;
        private readonly UserManager<ApplicationIdentityUser> userManager;
        private readonly IAqarUserRepository aqarUser;
        private readonly IEmailServiceRepository emailService;
        private readonly ILogger<EmailServiceRepository> logger;
        private readonly IWebHostEnvironment webHostEnvironment;
        private readonly IConfiguration config;
        private readonly IStateRepository state;
        private readonly ITypesOfAqarRepository types;
        private readonly IOfferTypeRepository offertype;
        private readonly WhatsAppService whatsAppService;
        private readonly IOuPartenersRepository partners;
        private readonly Context context;
        private readonly IOfferTypeRepository offertypes;
        private readonly ITypesOfAqarRepository typesoAqar;
        private readonly IMarketingRepository marketing;
        private readonly CrmCatalogService crmCatalogService;
        private readonly CrmContentMirror crmMirror;
        private readonly IMemoryCache cache;

        public AqarController(IAqarRepository aqar,
                              UserManager<ApplicationIdentityUser> userManager,
                              IAqarUserRepository AqarUser,
                              IEmailServiceRepository emailService,
                              ILogger<EmailServiceRepository> logger,
                              IWebHostEnvironment webHostEnvironment,
                              IConfiguration config,
                              IStateRepository state,
                              ITypesOfAqarRepository types,
                              IOfferTypeRepository offertype,
                              WhatsAppService whatsAppService,
                              IOuPartenersRepository partners,
                              Context context,
                              IOfferTypeRepository offertypes,
                              ITypesOfAqarRepository typesoAqar,
                              IMarketingRepository marketing,
                              CrmCatalogService crmCatalogService,
                              CrmContentMirror crmMirror,
                              IMemoryCache cache
                              )
        {
            //this.context = context;
            this.aqar = aqar;
            this.userManager = userManager;
            this.aqarUser = AqarUser;
            this.emailService = emailService;
            this.logger = logger;
            this.webHostEnvironment = webHostEnvironment;
            this.config = config;
            this.state = state;
            this.types = types;
            this.offertype = offertype;
            this.whatsAppService = whatsAppService;
            this.partners = partners;
            this.context = context;
            this.offertypes = offertypes;
            this.typesoAqar = typesoAqar;
            this.marketing = marketing;
            this.crmCatalogService = crmCatalogService;
            this.crmMirror = crmMirror;
            this.cache = cache;
        }

        //public IActionResult AqarSell()
        //{
        //    List<Aqar> Aqars = aqar.GetAll();
        //    return View(Aqars);
        //}
        [HttpGet]
        public async Task<IActionResult> AqarSell(
            string offerType = "All",
            string typeOfAqar = "All",
            string? region = null,
            int? minArea = null,
            int? maxArea = null,
            int? minPrice = null,
            int? maxPrice = null,
            string? target = null,
            bool featuredOnly = false,
            string? search = null)
        {
            try
            {
                var crmCatalog = await crmCatalogService.GetCatalogAsync(HttpContext.RequestAborted);
                if (crmCatalog?.Properties is not null)
                {
                    return RenderCrmCatalog(
                        crmCatalog,
                        offerType,
                        typeOfAqar,
                        region,
                        minArea,
                        maxArea,
                        minPrice,
                        maxPrice,
                        target,
                        featuredOnly,
                        search);
                }

                var query = context.Aqars
                    .AsNoTracking()
                    .Include(a => a.state)
                    .Include(a => a.offerType)
                    .Include(a => a.TypesOfAqar)
                    .Where(a => !a.SoftDelete)
                    .AsQueryable();

                if (!string.IsNullOrWhiteSpace(search))
                {
                    string searchTerm = search.Trim();
                    query = query.Where(a =>
                        (a.Region != null && a.Region.Contains(searchTerm))
                        || (a.Target != null && a.Target.Contains(searchTerm))
                        || (a.Description != null && a.Description.Contains(searchTerm))
                        || (a.TypesOfAqar != null && a.TypesOfAqar.Name != null && a.TypesOfAqar.Name.Contains(searchTerm))
                        || (a.offerType != null && a.offerType.Name != null && a.offerType.Name.Contains(searchTerm)));
                }

                if (offerType != "All")
                {
                    query = query.Where(a => a.offerType.Name == offerType);
                }

                if (typeOfAqar != "All")
                {
                    query = query.Where(a => a.TypesOfAqar.Name == typeOfAqar);
                }

                if (!string.IsNullOrWhiteSpace(region) && region != "All")
                {
                    string normalizedRegion = region.Trim();
                    query = query.Where(a => a.Region == normalizedRegion);
                }

                if (!string.IsNullOrWhiteSpace(target) && target != "All")
                {
                    string normalizedTarget = target.Trim();
                    query = query.Where(a => a.Target == normalizedTarget);
                }

                if (minArea.HasValue)
                {
                    query = query.Where(a => a.Area >= minArea.Value);
                }

                if (maxArea.HasValue)
                {
                    query = query.Where(a => a.Area <= maxArea.Value);
                }

                if (minPrice.HasValue)
                {
                    query = query.Where(a => a.Price >= minPrice.Value);
                }

                if (maxPrice.HasValue)
                {
                    query = query.Where(a => a.Price <= maxPrice.Value);
                }

                if (featuredOnly)
                {
                    query = query.Where(a => a.IsFeatured);
                }

                var sortedQuery = query
                    .OrderByDescending(a => a.IsFeatured)
                    .ThenBy(a => a.TargetRank)
                    .ThenBy(a => a.TypeRank)
                    .ThenBy(a => a.RegionRank)
                    .ThenByDescending(a => a.PostDate)
                    .ThenByDescending(a => a.Id);

                var sliderPool = await sortedQuery
                    .Take(180)
                    .ToListAsync(HttpContext.RequestAborted);

                ViewBag.AllAqars = sliderPool.Take(36).ToList();
                ViewBag.SaleAqars = sliderPool
                    .Where(a => IsSaleOffer(a.offerType?.Name))
                    .Take(36)
                    .ToList();
                ViewBag.RentAqars = sliderPool
                    .Where(a => IsRentOffer(a.offerType?.Name))
                    .Take(36)
                    .ToList();
                ViewBag.RegionSliderGroups = sliderPool
                    .Where(a => !string.IsNullOrWhiteSpace(a.Region))
                    .GroupBy(a => a.Region.Trim())
                    .Where(group => group.Count() > 7)
                    .OrderByDescending(group => group.Count())
                    .ThenBy(group => group.Key)
                    .Take(8)
                    .ToDictionary(
                        group => group.Key,
                        group => group
                            .OrderBy(a => a.RegionRank)
                            .ThenByDescending(a => a.PostDate)
                            .ThenByDescending(a => a.Id)
                            .Take(24)
                            .ToList());

                // These four lists only feed the filter dropdowns, which change far more
                // slowly than the listings, so they are cached rather than re-queried per
                // request. The offer-type and property-type lists used to run one correlated
                // COUNT per lookup row; a single grouped query answers both.
                ViewBag.OfferTypes = new SelectList(GetUsedOfferTypeNames().Prepend("All"));
                ViewBag.TypeOfAqars = new SelectList(GetUsedTypeNames().Prepend("All"));
                ViewBag.Targets = new SelectList(GetTargetLookupValues(), target);
                ViewBag.Regions = new SelectList(GetRegionLookupValues(), region);

                ViewBag.SelectedOfferType = offerType;
                ViewBag.SelectedTypeOfAqar = typeOfAqar;
                ViewBag.SelectedRegion = region ?? "All";
                ViewBag.SelectedTarget = target ?? "All";
                ViewBag.SelectedMinArea = minArea;
                ViewBag.SelectedMaxArea = maxArea;
                ViewBag.SelectedMinPrice = minPrice;
                ViewBag.SelectedMaxPrice = maxPrice;
                ViewBag.FeaturedOnly = featuredOnly;
                ViewBag.SelectedSearch = search ?? string.Empty;

                return View(sliderPool);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error in AqarSell");
                return StatusCode(StatusCodes.Status500InternalServerError, "Internal server error.");
            }
        }

        private IActionResult RenderCrmCatalog(
            CrmCatalog catalog,
            string offerType,
            string typeOfAqar,
            string? region,
            int? minArea,
            int? maxArea,
            int? minPrice,
            int? maxPrice,
            string? target,
            bool featuredOnly,
            string? search)
        {
            IEnumerable<Aqar> query = catalog.ToAqars();

            if (!string.IsNullOrWhiteSpace(search))
            {
                string searchTerm = search.Trim();
                query = query.Where(item =>
                    ContainsIgnoreCase(item.CatalogTitle, searchTerm)
                    || ContainsIgnoreCase(item.Region, searchTerm)
                    || ContainsIgnoreCase(item.Target, searchTerm)
                    || ContainsIgnoreCase(item.TypesOfAqar?.Name, searchTerm)
                    || ContainsIgnoreCase(item.offerType?.Name, searchTerm)
                    || item.NoOfAqar.ToString().Contains(searchTerm, StringComparison.OrdinalIgnoreCase));
            }

            if (offerType != "All")
            {
                query = query.Where(item =>
                    string.Equals(item.offerType?.Name, offerType, StringComparison.OrdinalIgnoreCase));
            }

            if (typeOfAqar != "All")
            {
                query = query.Where(item =>
                    string.Equals(item.TypesOfAqar?.Name, typeOfAqar, StringComparison.OrdinalIgnoreCase));
            }

            if (!string.IsNullOrWhiteSpace(region) && region != "All")
            {
                query = query.Where(item =>
                    string.Equals(item.Region, region, StringComparison.OrdinalIgnoreCase));
            }

            if (!string.IsNullOrWhiteSpace(target) && target != "All")
            {
                query = query.Where(item =>
                    string.Equals(item.Target, target, StringComparison.OrdinalIgnoreCase));
            }

            if (minArea.HasValue) query = query.Where(item => item.Area >= minArea.Value);
            if (maxArea.HasValue) query = query.Where(item => item.Area <= maxArea.Value);
            if (minPrice.HasValue) query = query.Where(item => item.Price >= minPrice.Value);
            if (maxPrice.HasValue) query = query.Where(item => item.Price <= maxPrice.Value);
            if (featuredOnly) query = query.Where(item => item.IsFeatured);

            var sliderPool = query
                .OrderByDescending(item => item.IsFeatured)
                .ThenBy(item => item.TypeRank)
                .Take(180)
                .ToList();

            ViewBag.AllAqars = sliderPool.Take(36).ToList();
            ViewBag.SaleAqars = sliderPool
                .Where(item => IsSaleOffer(item.offerType?.Name))
                .Take(36)
                .ToList();
            ViewBag.RentAqars = sliderPool
                .Where(item => IsRentOffer(item.offerType?.Name))
                .Take(36)
                .ToList();
            ViewBag.RegionSliderGroups = sliderPool
                .Where(item => !string.IsNullOrWhiteSpace(item.Region))
                .GroupBy(item => item.Region.Trim())
                .Where(group => group.Count() > 7)
                .OrderByDescending(group => group.Count())
                .ThenBy(group => group.Key)
                .Take(8)
                .ToDictionary(group => group.Key, group => group.Take(24).ToList());

            var targetNames = (catalog.Targets ?? new List<CrmLookup>())
                .Where(item => !string.IsNullOrWhiteSpace(item.Name))
                .OrderBy(item => item.Order)
                .Select(item => item.Name!)
                .Distinct()
                .ToList();
            var typeNames = (catalog.Types ?? new List<CrmLookup>())
                .Where(item => !string.IsNullOrWhiteSpace(item.Name))
                .OrderBy(item => item.Order)
                .Select(item => item.Name!)
                .Distinct()
                .ToList();
            var regionNames = (catalog.Regions ?? new List<CrmLookup>())
                .Where(item => !string.IsNullOrWhiteSpace(item.Name))
                .OrderBy(item => item.Order)
                .Select(item => item.Name!)
                .Distinct()
                .ToList();

            ViewBag.OfferTypes = new SelectList(targetNames.Prepend("All"));
            ViewBag.TypeOfAqars = new SelectList(typeNames.Prepend("All"));
            ViewBag.Targets = new SelectList(targetNames.Prepend("All"), target);
            ViewBag.Regions = new SelectList(regionNames.Prepend("All"), region);
            ViewBag.SelectedOfferType = offerType;
            ViewBag.SelectedTypeOfAqar = typeOfAqar;
            ViewBag.SelectedRegion = region ?? "All";
            ViewBag.SelectedTarget = target ?? "All";
            ViewBag.SelectedMinArea = minArea;
            ViewBag.SelectedMaxArea = maxArea;
            ViewBag.SelectedMinPrice = minPrice;
            ViewBag.SelectedMaxPrice = maxPrice;
            ViewBag.FeaturedOnly = featuredOnly;
            ViewBag.SelectedSearch = search ?? string.Empty;
            ViewBag.CatalogSource = "crm";

            return View(sliderPool);
        }

        private static bool ContainsIgnoreCase(string? source, string value)
        {
            return !string.IsNullOrWhiteSpace(source)
                && source.Contains(value, StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsSaleOffer(string? offerName)
        {
            return NormalizeArabicForMatch(offerName).Contains("بيع");
        }

        private static bool IsRentOffer(string? offerName)
        {
            return NormalizeArabicForMatch(offerName).Contains("ايجار");
        }

        private static string NormalizeArabicForMatch(string? value)
        {
            return (value ?? string.Empty)
                .Trim()
                .Replace("أ", "ا")
                .Replace("إ", "ا")
                .Replace("آ", "ا")
                .Replace("ى", "ي");
        }

        public IActionResult AqarRent()
        {
            return View();
        }

        public async Task<IActionResult> Details(int? AqarId, string? catalogId = null)
        {
            try
            {
                if (!string.IsNullOrWhiteSpace(catalogId))
                {
                    var catalog = await crmCatalogService.GetCatalogAsync(HttpContext.RequestAborted);
                    var catalogProperty = catalog?.FindProperty(catalogId);
                    if (catalog is null || catalogProperty is null)
                    {
                        return NotFound("Property not found or is no longer published to the web.");
                    }

                    ViewData["AllOffers"] = new List<UsersApplyToOffers>();
                    ViewBag.IsAuthorized = User.Identity?.IsAuthenticated == true;
                    ViewBag.IsCatalogProperty = true;
                    // The booking form only needs three columns to prefill itself, not the
                    // full tracked user row userManager.GetUserAsync would load and track.
                    ViewBag.CurrentUser = User.Identity?.IsAuthenticated == true
                        ? await context.Users
                            .AsNoTracking()
                            .Where(u => u.Id == userManager.GetUserId(User))
                            .Select(u => new ApplicationIdentityUser
                            {
                                UserName = u.UserName,
                                PhoneNumber = u.PhoneNumber,
                                Email = u.Email
                            })
                            .FirstOrDefaultAsync(HttpContext.RequestAborted)
                        : null;
                    return View(catalogProperty.ToAqar(catalog));
                }

                if (!AqarId.HasValue || AqarId.Value <= 0)
                {
                    return BadRequest("Invalid property ID.");
                }
                Aqar? AqarData = await context.Aqars
                    .AsNoTracking()
                    .Include(a => a.state)
                    .Include(a => a.offerType)
                    .Include(a => a.TypesOfAqar)
                    .FirstOrDefaultAsync(
                        a => a.Id == AqarId.Value && !a.SoftDelete,
                        HttpContext.RequestAborted);
                if (AqarData == null || AqarData.SoftDelete)
                {
                    return NotFound("Property not found or has been deleted.");
                }
                var topOffers = await context.AqarUsers
                    .AsNoTracking()
                    .Where(offer => offer.AqarId == AqarId.Value)
                    .OrderByDescending(offer => offer.PriceOffer)
                    .Take(5)
                    .Join(
                        userManager.Users.AsNoTracking(),
                        offer => offer.UserId,
                        user => user.Id,
                        (offer, user) => new { offer.PriceOffer, user.UserName })
                    .ToListAsync(HttpContext.RequestAborted);

                int serialNumber = 1;
                List<UsersApplyToOffers> Applies = topOffers
                    .Select(offer => new UsersApplyToOffers
                    {
                        Id = serialNumber++,
                        Name = offer.UserName,
                        Offers = offer.PriceOffer
                    })
                    .ToList();
                ViewData["AllOffers"] = Applies ?? new List<UsersApplyToOffers>();
                bool isAuthorized = User.Identity.IsAuthenticated;
                ViewBag.IsAuthorized = isAuthorized;
                return View(AqarData);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Exception in Details action");
                return RedirectToAction("Error", "Home");
            }
        }
        [HttpGet]
        [Authorize]
        public async Task<IActionResult> Marketing()
        {
            var catalog = await crmCatalogService.GetCatalogAsync(HttpContext.RequestAborted);
            PopulateCrmRequestDropdowns(catalog);
            ViewBag.RequestsEnabled = catalog?.Settings?.AllowMarketingRequests != false;
            //var actionList = new List<SelectListItem>
            //{
            //    new SelectListItem { Value = "قيد التنفيذ", Text = "قيد التنفيذ" },
            //    new SelectListItem { Value = "تم التواصل", Text = "تم التواصل" },
            //    new SelectListItem { Value = "تم الإعلان", Text = "تم الإعلان" },
            //    new SelectListItem { Value = "لم يتم الاتفاق", Text = "لم يتم الاتفاق" }
            //};

            //ViewBag.ActionList = actionList;

            return View();
        }
        [HttpPost]
        [EnableRateLimiting("forms")]
        [ValidateAntiForgeryToken]
        [Authorize]
        public async Task<IActionResult> Marketing(Marketing marketingData)
        {
            var user = await userManager.GetUserAsync(User);
            marketingData.UserId = user?.Id;
            marketingData.Name = user?.UserName ?? marketingData.Name;
            marketingData.phone = user?.PhoneNumber ?? marketingData.phone;
            marketingData.Address = user?.Address ?? marketingData.Address;
            marketingData.states = string.IsNullOrWhiteSpace(marketingData.Target) ? marketingData.states : marketingData.Target;

            ModelState.Remove("Name");
            ModelState.Remove("phone");
            ModelState.Remove("Address");
            ModelState.Remove("states");

            if (!ModelState.IsValid)
            {
                var invalidCatalog = await crmCatalogService.GetCatalogAsync(HttpContext.RequestAborted);
                PopulateCrmRequestDropdowns(invalidCatalog, marketingData.TypeOfAqar, marketingData.Target, marketingData.Region);
                ViewBag.RequestsEnabled = invalidCatalog?.Settings?.AllowMarketingRequests != false;
                return View(marketingData);
            }

            try
            {
                await crmCatalogService.SubmitMarketingAsync(new CrmMarketingSubmission
                {
                    UserId = user?.Id ?? string.Empty,
                    UserName = marketingData.Name ?? string.Empty,
                    UserPhone = marketingData.phone ?? string.Empty,
                    UserEmail = user?.Email ?? string.Empty,
                    UserAddress = marketingData.Address ?? string.Empty,
                    PropertyNo = Math.Max(0, marketingData.AqarNo),
                    Type = marketingData.TypeOfAqar ?? string.Empty,
                    Target = marketingData.Target ?? string.Empty,
                    Region = marketingData.Region ?? string.Empty,
                    Area = marketingData.Area,
                    Price = marketingData.Price,
                    Rooms = marketingData.Rooms,
                    PlotNumber = marketingData.PlotNumber ?? string.Empty,
                    Description = marketingData.Description ?? string.Empty
                }, HttpContext.RequestAborted);
                TempData["MarketingRequestSuccess"] = "تم إرسال طلب التسويق إلى مركز الطلبات في الـCRM بنجاح.";
                return RedirectToAction("Marketing");
            }
            catch (CrmIntegrationException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                var catalog = await crmCatalogService.GetCatalogAsync(HttpContext.RequestAborted);
                PopulateCrmRequestDropdowns(catalog, marketingData.TypeOfAqar, marketingData.Target, marketingData.Region);
                ViewBag.RequestsEnabled = catalog?.Settings?.AllowMarketingRequests != false;
                return View(marketingData);
            }
        }

        [HttpGet]
        [Authorize]
        public async Task<IActionResult> PurchaseRequests(int page = 1, int pageSize = 8)
        {
            var userId = userManager.GetUserId(User);
            pageSize = Math.Clamp(pageSize, 4, 24);
            List<CrmPublicPurchaseRequest> requests;
            try
            {
                requests = await crmCatalogService.GetPublicPurchaseRequestsAsync(
                    userId,
                    HttpContext.RequestAborted);
            }
            catch (CrmIntegrationException ex)
            {
                logger.LogWarning(ex, "Unable to load CRM purchase requests");
                requests = new List<CrmPublicPurchaseRequest>();
                ViewBag.RequestsError = ex.Message;
            }

            int totalItems = requests.Count;
            int totalPages = (int)Math.Ceiling(totalItems / (double)pageSize);
            if (page < 1) page = 1;
            if (page > totalPages) page = totalPages;
            if (totalPages == 0) page = 1;

            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalItems = totalItems;
            ViewBag.CurrentUserId = userId;

            return View(requests.Skip((page - 1) * pageSize).Take(pageSize).ToList());
        }

        [HttpGet]
        [Authorize]
        public async Task<IActionResult> PurchaseRequest()
        {
            var user = await userManager.GetUserAsync(User);
            var catalog = await crmCatalogService.GetCatalogAsync(HttpContext.RequestAborted);
            PopulateCrmPurchaseLookups(catalog);
            ViewBag.CurrentUser = user;
            ViewBag.RequestsEnabled = catalog?.Settings?.AllowPurchaseRequests != false;
            return View(new PurchaseRequest());
        }

        [HttpPost]
        [EnableRateLimiting("forms")]
        [ValidateAntiForgeryToken]
        [Authorize]
        public async Task<IActionResult> PurchaseRequest(PurchaseRequest request)
        {
            var user = await userManager.GetUserAsync(User);
            request.UserId = user?.Id;
            request.Name = user?.UserName ?? request.Name;
            request.Phone = user?.PhoneNumber ?? request.Phone;
            request.Email = user?.Email ?? request.Email;

            ModelState.Remove("Name");
            ModelState.Remove("Phone");
            ModelState.Remove("Email");

            if (!ModelState.IsValid)
            {
                var invalidCatalog = await crmCatalogService.GetCatalogAsync(HttpContext.RequestAborted);
                PopulateCrmPurchaseLookups(invalidCatalog, request.TypeOfAqar, request.OfferType, request.Region);
                ViewBag.CurrentUser = user;
                ViewBag.RequestsEnabled = invalidCatalog?.Settings?.AllowPurchaseRequests != false;
                return View(request);
            }

            try
            {
                await crmCatalogService.SubmitPurchaseAsync(new CrmPurchaseSubmission
                {
                    UserId = user?.Id ?? string.Empty,
                    UserName = request.Name,
                    UserPhone = request.Phone,
                    UserEmail = request.Email ?? string.Empty,
                    Region = request.Region,
                    Type = request.TypeOfAqar ?? string.Empty,
                    Target = request.OfferType ?? string.Empty,
                    MinBudget = request.MinBudget,
                    MaxBudget = request.MaxBudget,
                    MinArea = request.MinArea,
                    Description = request.Description ?? string.Empty
                }, HttpContext.RequestAborted);
                TempData["PurchaseRequestSuccess"] = "تم إرسال طلب الشراء إلى مركز الطلبات في الـCRM. سيظهر بعد مراجعة الإدارة.";
                return RedirectToAction("PurchaseRequests");
            }
            catch (CrmIntegrationException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                var catalog = await crmCatalogService.GetCatalogAsync(HttpContext.RequestAborted);
                PopulateCrmPurchaseLookups(catalog, request.TypeOfAqar, request.OfferType, request.Region);
                ViewBag.CurrentUser = user;
                ViewBag.RequestsEnabled = catalog?.Settings?.AllowPurchaseRequests != false;
                return View(request);
            }
        }

        [HttpPost]
        [EnableRateLimiting("forms")]
        [ValidateAntiForgeryToken]
        [Authorize]
        public async Task<IActionResult> TogglePurchaseRequestInterest(string id)
        {
            var userId = userManager.GetUserId(User);
            if (string.IsNullOrWhiteSpace(userId)) return Challenge();
            var user = await userManager.GetUserAsync(User);
            if (user is null) return Challenge();

            try
            {
                await crmCatalogService.TogglePurchaseInterestAsync(new CrmInterestSubmission
                {
                    UserId = userId,
                    UserName = user.UserName ?? string.Empty,
                    UserPhone = user.PhoneNumber ?? string.Empty,
                    UserEmail = user.Email ?? string.Empty,
                    RequestId = id
                }, HttpContext.RequestAborted);
                TempData["PurchaseRequestSuccess"] = "تم تحديث اهتمامك بالطلب في مركز الـCRM.";
            }
            catch (CrmIntegrationException ex)
            {
                TempData["PurchaseRequestError"] = ex.Message;
            }
            return RedirectToAction("PurchaseRequests");
        }

        [HttpPost]
        [EnableRateLimiting("forms")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BookInspection(InspectionBookingViewModel booking)
        {
            if (booking.BookingDateTime <= DateTime.Now)
            {
                ModelState.AddModelError(nameof(booking.BookingDateTime), "اختر موعد معاينة في المستقبل.");
            }

            if (!ModelState.IsValid)
            {
                TempData["BookingError"] = string.Join(
                    " ",
                    ModelState.Values
                        .SelectMany(value => value.Errors)
                        .Select(error => error.ErrorMessage)
                        .Where(message => !string.IsNullOrWhiteSpace(message)));
                return RedirectToAction(nameof(Details), new { catalogId = booking.PropertyId });
            }

            var user = User.Identity?.IsAuthenticated == true
                ? await userManager.GetUserAsync(User)
                : null;
            try
            {
                await crmCatalogService.SubmitBookingAsync(new CrmBookingSubmission
                {
                    UserId = user?.Id ?? $"{booking.Phone}:{booking.Name}",
                    UserName = booking.Name,
                    UserPhone = booking.Phone,
                    UserEmail = booking.Email ?? string.Empty,
                    PropertyId = booking.PropertyId,
                    BookingDateTime = booking.BookingDateTime.ToUniversalTime().ToString("O"),
                    Notes = booking.Notes ?? string.Empty
                }, HttpContext.RequestAborted);
                TempData["BookingSuccess"] = "تم حجز طلب المعاينة وإرساله إلى شاشة المواعيد والمعاينات في الـCRM.";
            }
            catch (CrmIntegrationException ex)
            {
                TempData["BookingError"] = ex.Message;
            }
            return RedirectToAction(nameof(Details), new { catalogId = booking.PropertyId });
        }

        // Was synchronous: two blocking EF Core calls (Count then ToList) each held a
        // thread pool worker for the full SQL round trip. The table itself is tiny and
        // well-indexed (a direct query measures ~23ms), so the slowness was never the
        // database — it was requests queuing for a thread pool that starves under burst
        // concurrency because .NET only injects new worker threads slowly by design.
        // Measured: 30 concurrent requests to this action, 5 never completed within 30s.
        // Converting to the async EF methods below frees the thread while waiting on I/O
        // instead of blocking it, which is what a page real visitors browse concurrently
        // needs.
        public async Task<IActionResult> GetAqarbyArea(int AqarArea, int page = 1, int pageSize = 6)
        {
            pageSize = Math.Clamp(pageSize, 1, 24);
            var query = context.Aqars
                .AsNoTracking()
                .Include(a => a.state)
                .Include(a => a.offerType)
                .Include(a => a.TypesOfAqar)
                .Where(a => a.Area == AqarArea && !a.SoftDelete)
                .OrderByDescending(a => a.IsFeatured)
                .ThenBy(a => a.TargetRank)
                .ThenBy(a => a.TypeRank)
                .ThenByDescending(a => a.PostDate)
                .ThenByDescending(a => a.Id);

            int totalItems = await query.CountAsync();
            int totalPages = (int)Math.Ceiling(totalItems / (double)pageSize);
            if (page < 1) page = 1;
            if (page > totalPages) page = totalPages;
            if (totalPages == 0) page = 1;

            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalItems = totalItems;
            ViewBag.AqarArea = AqarArea;

            return View(await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync());
        }

        [HttpGet]
        public async Task<IActionResult> Applyoffer(int AqarId, int Minprice)
        {
            ViewData["Minprice"] = Minprice;
            ViewData["AqarId"] = AqarId;

            var userId = userManager.GetUserId(User);
            var existingOffer = !string.IsNullOrEmpty(userId) &&
                await context.AqarUsers
                    .AsNoTracking()
                    .AnyAsync(o => o.UserId == userId && o.AqarId == AqarId);

            ViewData["ShowApply"] = !existingOffer;
            ViewData["ShowUpdate"] = existingOffer;

            return View();
        }

        [HttpPost]
        [EnableRateLimiting("forms")]
        public async Task<IActionResult> Applyoffer(ApplyOfferViewModel Offerdata)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    // Flash model state errors back
                    return View("ApplyOffer", Offerdata);
                }
                // pass for application mail :vmcf uivo opaq lwqo

                if (Offerdata.OfferNumber >= Offerdata.Minprice)
                {
                    AqarUser offer = new AqarUser();
                    offer.UserId = userManager.GetUserId(User);
                    offer.AqarId = Offerdata.AqarNo;
                    offer.Time = DateTime.Now;
                    offer.PriceOffer = Offerdata.OfferNumber;
                    aqarUser.Add(offer);
                    aqarUser.Save();

                    string subject = "New Offer Added";
                    string body = $@"

                        <table align=""center"" border=""0"" cellpadding=""0"" cellspacing=""0"" width=""100%"" style=""max-width: 600px; background-color: #ffffff; margin-top: 30px; border-radius: 12px; box-shadow: 0 6px 16px rgba(0,0,0,0.1); font-size: 16px; color: #333333;"">
                            <tr>
                                <td align=""center"" bgcolor=""#007BFF"" style=""padding: 25px 20px; border-top-left-radius: 12px; border-top-right-radius: 12px;"">
                                    <h1 style=""color: #ffffff; font-size: 24px; margin: 0;"">تم استلام عرض جديد</h1>
                                </td>
                            </tr>

                            <tr>
                                <td style=""padding: 30px 25px; text-align: right;"">
                                    <p style=""margin-bottom: 20px; font-size: 18px; color: #333;"">مرحبًا،</p>
                                    <p style=""margin-bottom: 20px; font-size: 16px; color: #555;"">
                                        تم إضافة عرض جديد من قبل المستخدم:
                                    </p>

                                    <ul style=""text-align: right; padding-right: 20px; list-style: none;"">
                                        <li style=""margin-bottom: 10px;""><strong style=""color: #007BFF;"">الاسم:</strong> {User.Identity.Name}</li>
                                        <li style=""margin-bottom: 10px;""><strong style=""color: #007BFF;"">قيمة العرض:</strong> {Offerdata.OfferNumber}</li>
                                    </ul>

                                    <p style=""margin-top: 30px; font-size: 16px; color: #555;"">
                                        تحياتي,<br><strong>مهندسيتو أحمد فرغلى</strong>
                                    </p>
                                </td>
                            </tr>

                            <tr>
                                <td bgcolor=""#f0f0f0"" style=""padding: 15px; text-align: center; font-size: 14px; color: #888888; border-bottom-left-radius: 12px; border-bottom-right-radius: 12px;"">
                                    © 2025 مهندسيتو عقار. جميع الحقوق محفوظة.
                                </td>
                            </tr>
                        </table>";

                    string toEmail = config["AdminNotifications:Email"] ?? string.Empty;
                    //await emailService.SendEmail(toEmail, subject, body);

                    //Whats App Message
                    var accountSid = config["Twilio:AccountSid"];
                    var authToken = config["Twilio:AuthToken"];
                    var fromNumber = config["Twilio:WhatsAppFromNumber"];
                    WhatsAppMessage message = new WhatsAppMessage();
                    message.Body = "تم بنجاح";
                    message.To = config["AdminNotifications:WhatsAppToNumber"] ?? string.Empty;
                    TwilioClient.Init(accountSid, authToken);

                    var twilioMessage = MessageResource.Create(
                        body: message.Body,
                        from: new Twilio.Types.PhoneNumber(fromNumber),
                        to: new Twilio.Types.PhoneNumber(message.To)
                           );
                    //End Whats App Message

                    //Start Whats App Bussienes
                    //    try
                    //    {
                    //        string recipientNumber = "201028634171"; // Format: "201234567890" (no +)
                    //        string templateName = "order_confirmation"; // Pre-approved template name
                    //        var templateVariables = new[]
                    //        {
                    //    new { type = "text", text = "Ahmed Farghaly" }, // Replace {{1}} in the template
                    //    new { type = "text", text = "Mohandseto Aqar" } // Replace {{2}} in the template
                    //};

                    //        await whatsAppService.SendTemplateMessage(recipientNumber, templateName, templateVariables);
                    //        //return View("Success");
                    //    }
                    //    catch (Exception ex)
                    //    {
                    //        return View("Error", ex.Message);
                    //    }
                    try
                    {
                        string recipientNumber = "201208887744"; // Recipient's phone number (without +)
                        string templateName = "hello_world"; // Name of your approved template

                        await whatsAppService.SendStaticTemplateMessage(recipientNumber, templateName);
                        //return View("Success");
                    }
                    catch (Exception ex)
                    {
                        //return View("Error", ex.Message);
                    }

                    // End Whats App Busssines
                    try
                    {
                        await emailService.SendEmail(toEmail, subject, body);
                        ViewBag.Message = "Email sent successfully!";
                    }
                    catch (Exception ex)
                    {
                        logger.LogError(ex, "Failed to send offer notification email");
                        ViewBag.Message = $"Error: Failed to send email notification. Please try again later.";
                        // Consider storing failed emails for retry
                    }
                    return RedirectToAction("Details", new { AqarId = Offerdata.AqarNo });
                }
                return RedirectToAction("Applyoffer", new { AqarId = Offerdata.AqarNo, Minprice = Offerdata.Minprice });
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error applying offer");
                ModelState.AddModelError("", "Failed to submit offer. Please try again.");
                return View("ApplyOffer", Offerdata);
            }
        }

        [HttpPost]
        [EnableRateLimiting("forms")]
        public async Task<IActionResult> UpdateOfferAsync(ApplyOfferViewModel Offerdata)
        {
            string userId = userManager.GetUserId(User);
            AqarUser orgoffer = aqarUser.ReturnOldOffer(userId, Offerdata.AqarNo);

            if (Offerdata.OfferNumber > orgoffer.PriceOffer)
            {
                //AqarUser offer = new AqarUser();
                orgoffer.UserId = userId;
                orgoffer.AqarId = Offerdata.AqarNo;
                orgoffer.Time = DateTime.Now;
                orgoffer.PriceOffer = Offerdata.OfferNumber;
                aqarUser.Update(orgoffer);
                aqarUser.Save();

                string subject = " Offer Updated";
                string body = $@"

                        <table align=""center"" border=""0"" cellpadding=""0"" cellspacing=""0"" width=""100%"" style=""max-width: 600px; background-color: #ffffff; margin-top: 30px; border-radius: 12px; box-shadow: 0 6px 16px rgba(0,0,0,0.1); font-size: 16px; color: #333333;"">
                            <tr>
                                <td align=""center"" bgcolor=""#007BFF"" style=""padding: 25px 20px; border-top-left-radius: 12px; border-top-right-radius: 12px;"">
                                    <h1 style=""color: #ffffff; font-size: 24px; margin: 0;"">تم تعديل عرض </h1>
                                </td>
                            </tr>

                            <tr>
                                <td style=""padding: 30px 25px; text-align: right;"">
                                    <p style=""margin-bottom: 20px; font-size: 18px; color: #333;"">مرحبًا،</p>
                                    <p style=""margin-bottom: 20px; font-size: 16px; color: #555;"">
                                        تم تعديل عرض  من قبل المستخدم:
                                    </p>

                                    <ul style=""text-align: right; padding-right: 20px; list-style: none;"">
                                        <li style=""margin-bottom: 10px;""><strong style=""color: #007BFF;"">Aqar No:</strong> ##{Offerdata.AqarNo}##</li>

                                        <li style=""margin-bottom: 10px;""><strong style=""color: #007BFF;"">Name:</strong> ##{User.Identity.Name}##</li>
                                        <li style=""margin-bottom: 10px;""><strong style=""color: #007BFF;"">Value:</strong> ##{Offerdata.OfferNumber}##</li>
                                    </ul>

                                    <p style=""margin-top: 30px; font-size: 16px; color: #555;"">
                                        تحياتي,<br><strong>مهندسيتو أحمد فرغلى</strong>
                                    </p>
                                </td>
                            </tr>

                            <tr>
                                <td bgcolor=""#f0f0f0"" style=""padding: 15px; text-align: center; font-size: 14px; color: #888888; border-bottom-left-radius: 12px; border-bottom-right-radius: 12px;"">
                                    © 2025 مهندسيتو عقار. جميع الحقوق محفوظة.
                                </td>
                            </tr>
                        </table>";

                string toEmail = config["AdminNotifications:Email"] ?? string.Empty;
                await emailService.SendEmail(toEmail, subject, body);


                return RedirectToAction("Details", new { AqarId = Offerdata.AqarNo });
            }
            return RedirectToAction("Applyoffer", new { AqarId = Offerdata.AqarNo, Minprice = Offerdata.Minprice });
        }

        public List<AqarUser> BestOffers(int AqarId)
        {
            return aqarUser.GetTopOffers(AqarId);
        }

        [HttpGet]
        [Authorize(Roles = "Admin,Moderator")]
        public IActionResult AddAqar()
        {
            PopulateAqarLookups();
            return View();
        }

        [Authorize(Roles = "Admin,Moderator")]
        [RequirePermission("properties", "add")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Add(AddAqarViewModel AqarData)
        {
            if (!ModelState.IsValid)
            {
                PopulateAqarLookups(AqarData.Type, AqarData.OfferType, AqarData.State, AqarData.PartnerId, AqarData.Target, AqarData.Region);
                return View("AddAqar", AqarData);
            }

            // Initialize variables
            string[] savedImagePaths = new string[8];
            bool saveFailed = false;
            Aqar data = new Aqar();
            string videoPath = null;

            try
            {
                // Process images in parallel (only for non-null images)
                var saveTasks = new List<Task<string>>();
                if (AqarData.Image1 != null) saveTasks.Add(SaveFile(AqarData.Image1, "photos/AqarImages"));
                if (AqarData.Image2 != null) saveTasks.Add(SaveFile(AqarData.Image2, "photos/AqarImages"));
                if (AqarData.Image3 != null) saveTasks.Add(SaveFile(AqarData.Image3, "photos/AqarImages"));
                if (AqarData.Image4 != null) saveTasks.Add(SaveFile(AqarData.Image4, "photos/AqarImages"));
                if (AqarData.Image5 != null) saveTasks.Add(SaveFile(AqarData.Image5, "photos/AqarImages"));
                if (AqarData.Image6 != null) saveTasks.Add(SaveFile(AqarData.Image6, "photos/AqarImages"));
                if (AqarData.Image7 != null) saveTasks.Add(SaveFile(AqarData.Image7, "photos/AqarImages"));
                if (AqarData.Image8 != null) saveTasks.Add(SaveFile(AqarData.Image8, "photos/AqarImages"));

                // Wait for all file operations to complete
                var savedImagePathsList = await Task.WhenAll(saveTasks);

                // Assign saved image paths to the corresponding fields
                for (int i = 0; i < savedImagePathsList.Length; i++)
                {
                    savedImagePaths[i] = savedImagePathsList[i];
                }

                // Save video file
                if (AqarData.VideoFile != null && AqarData.VideoFile.Length > 0)
                {
                    ValidateVideoFile(AqarData.VideoFile);
                    string uniqueFileName = Guid.NewGuid().ToString() + "_" + Path.GetFileName(AqarData.VideoFile.FileName);

                    videoPath = Path.Combine("uploads/videos", uniqueFileName); // Relative path
                    //videoPath = Path.Combine("/uploads/videos/", Guid.NewGuid().ToString() + "_" + AqarData.VideoFile.FileName);
                    var fullPath = Path.Combine(webHostEnvironment.WebRootPath, videoPath);

                    Directory.CreateDirectory(Path.GetDirectoryName(fullPath)); // Ensure directory exists
                    using (var stream = new FileStream(fullPath, FileMode.Create))
                    {
                        await AqarData.VideoFile.CopyToAsync(stream);
                    }
                }                // Map properties from ViewModel to Entity
                data = new Aqar
                {
                    Type = AqarData.Type,
                    OfferType = AqarData.OfferType,
                    Target = AqarData.Target,
                    Area = AqarData.Area,
                    Region = AqarData.Region,
                    NoOfRooms = AqarData.NoOfRooms,
                    NOOfBaths = AqarData.NOOfBaths,
                    NoOfHalls = AqarData.NoOfHalls,
                    NoOfAqar = AqarData.NoOfAqar,
                    MeterPrice=AqarData.MeterPrice,
                    Benefit = AqarData.Benefit,
                    Description = AqarData.Description,
                    State = AqarData.State,
                    EndDate = AqarData.EndDate,
                    Price = AqarData.Price,
                    IsFeatured = AqarData.IsFeatured,
                    TypeRank = AqarData.TypeRank,
                    TargetRank = AqarData.TargetRank,
                    RegionRank = AqarData.RegionRank,
                    PartnerId = AqarData.PartnerId,
                    VideoFile = videoPath, // Save the relative path of the video
                    PostDate = DateTime.Now, // Added timestamp
                    Image1 = savedImagePaths[0],
                    Image2 = savedImagePaths[1],
                    Image3 = savedImagePaths[2],
                    Image4 = savedImagePaths[3],
                    Image5 = savedImagePaths[4],
                    Image6 = savedImagePaths[5],
                    Image7 = savedImagePaths[6],
                    Image8 = savedImagePaths[7]
                };

                // Save Aqar data
                aqar.Add(data);
                aqar.Save(); // Changed to async version
                await PublishPropertyAsync(data);

                return RedirectToAction("Index", "Dashboard");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error adding Aqar");
                foreach (var path in savedImagePaths)
                {
                    if (!string.IsNullOrEmpty(path)) DeleteFile(path);
                }

                if (!string.IsNullOrEmpty(videoPath)) DeleteFile(videoPath);

                ModelState.AddModelError("", "An unexpected error occurred. Please try again.");
                PopulateAqarLookups(AqarData.Type, AqarData.OfferType, AqarData.State, AqarData.PartnerId, AqarData.Target, AqarData.Region);
                return View("AddAqar", AqarData);
            }
        }

        private void PopulateAqarLookups(int? selectedType = null, int? selectedOfferType = null, int? selectedState = null, int? selectedPartner = null, string? selectedTarget = null, string? selectedRegion = null)
        {
            ViewBag.States = new SelectList(state.GetAll(), "Id", "Name", selectedState);
            ViewBag.types = new SelectList(types.GetAll(), "Id", "Name", selectedType);
            ViewBag.offertype = new SelectList(offertype.GetAll(), "Id", "Name", selectedOfferType);
            ViewBag.Parteners = new SelectList(partners.GetAll(), "Id", "CompanyName", selectedPartner);
            ViewBag.Targets = new SelectList(GetTargetLookupValues(), selectedTarget);
            ViewBag.Regions = new SelectList(GetRegionLookupValues(), selectedRegion);
        }

        private void PopulateUpdateAqarLookups(int? selectedType = null, int? selectedOfferType = null, int? selectedState = null, int? selectedPartner = null, string? selectedTarget = null, string? selectedRegion = null)
        {
            ViewBag.Types = new SelectList(types.GetAll(), "Id", "Name", selectedType);
            ViewBag.OfferTypes = new SelectList(offertype.GetAll(), "Id", "Name", selectedOfferType);
            ViewBag.States = new SelectList(state.GetAll(), "Id", "Name", selectedState);
            ViewBag.Parteners = new SelectList(partners.GetAll(), "Id", "CompanyName", selectedPartner);
            ViewBag.Targets = new SelectList(GetTargetLookupValues(), selectedTarget);
            ViewBag.Regions = new SelectList(GetRegionLookupValues(), selectedRegion);
        }

        private void PopulateMarketingRequestDropdowns(string? selectedType = null, string? selectedTarget = null, string? selectedRegion = null)
        {
            ViewBag.Types = new SelectList(types.GetAll().Select(item => item.Name), selectedType);
            ViewBag.Targets = new SelectList(GetTargetLookupValues(), selectedTarget);
            ViewBag.Regions = new SelectList(GetRegionLookupValues(), selectedRegion);
        }

        private void PopulateCrmRequestDropdowns(
            CrmCatalog? catalog,
            string? selectedType = null,
            string? selectedTarget = null,
            string? selectedRegion = null)
        {
            if (catalog is null)
            {
                PopulateMarketingRequestDropdowns(selectedType, selectedTarget, selectedRegion);
                return;
            }

            ViewBag.Types = new SelectList(
                OrderedLookupNames(catalog.Types),
                selectedType);
            ViewBag.Targets = new SelectList(
                OrderedLookupNames(catalog.Targets),
                selectedTarget);
            ViewBag.Regions = new SelectList(
                OrderedLookupNames(catalog.Regions),
                selectedRegion);
        }

        private void PopulateCrmPurchaseLookups(
            CrmCatalog? catalog,
            string? selectedType = null,
            string? selectedTarget = null,
            string? selectedRegion = null)
        {
            if (catalog is null)
            {
                ViewBag.OfferTypes = new SelectList(
                    context.OfferType.AsNoTracking().Select(item => item.Name).ToList(),
                    selectedTarget);
                ViewBag.TypeOfAqars = new SelectList(
                    context.TypesOfAqar.AsNoTracking().Select(item => item.Name).ToList(),
                    selectedType);
                ViewBag.Regions = new SelectList(GetRegionLookupValues(), selectedRegion);
                return;
            }

            ViewBag.OfferTypes = new SelectList(
                OrderedLookupNames(catalog.Targets),
                selectedTarget);
            ViewBag.TypeOfAqars = new SelectList(
                OrderedLookupNames(catalog.Types),
                selectedType);
            ViewBag.Regions = new SelectList(
                OrderedLookupNames(catalog.Regions),
                selectedRegion);
        }

        private static List<string> OrderedLookupNames(IEnumerable<CrmLookup>? items)
        {
            return (items ?? Enumerable.Empty<CrmLookup>())
                .Where(item => !string.IsNullOrWhiteSpace(item.Name))
                .OrderBy(item => item.Order)
                .Select(item => item.Name!.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        /// <summary>
        /// Dropdown values change rarely but were re-queried on every form and listing
        /// render, so they are held briefly in memory. <see cref="LookupCacheLifetime"/> is
        /// short enough that an edit shows up without a restart.
        /// </summary>
        private static readonly TimeSpan LookupCacheLifetime = TimeSpan.FromMinutes(10);

        private List<string> GetCachedLookup(string key, Func<List<string>> load) =>
            cache.GetOrCreate(key, entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = LookupCacheLifetime;
                return load();
            }) ?? new List<string>();

        private List<string> GetTargetLookupValues() =>
            GetCachedLookup("lookups:aqar-targets", () =>
            {
                var values = context.AqarTargets
                    .AsNoTracking()
                    .Where(item => !item.SoftDelete)
                    .OrderBy(item => item.DisplayOrder)
                    .ThenBy(item => item.Name)
                    .Select(item => item.Name)
                    .ToList();

                return values.Count > 0
                    ? values
                    : context.Aqars.AsNoTracking()
                        .Where(item => !item.SoftDelete && item.Target != null && item.Target != "")
                        .Select(item => item.Target)
                        .Distinct()
                        .OrderBy(item => item)
                        .ToList();
            });

        private List<string> GetRegionLookupValues() =>
            GetCachedLookup("lookups:aqar-regions", () =>
            {
                var values = context.AqarRegions
                    .AsNoTracking()
                    .Where(item => !item.SoftDelete)
                    .OrderBy(item => item.DisplayOrder)
                    .ThenBy(item => item.Name)
                    .Select(item => item.Name)
                    .ToList();

                return values.Count > 0
                    ? values
                    : context.Aqars.AsNoTracking()
                        .Where(item => !item.SoftDelete && item.Region != null && item.Region != "")
                        .Select(item => item.Region)
                        .Distinct()
                        .OrderBy(item => item)
                        .ToList();
            });

        /// <summary>
        /// Offer types that at least one live property uses. One GROUP BY replaces the
        /// correlated COUNT this used to run per lookup row.
        /// </summary>
        private List<string> GetUsedOfferTypeNames() =>
            GetCachedLookup("lookups:used-offer-types", () => context.Aqars
                .AsNoTracking()
                .Where(a => !a.SoftDelete && a.offerType.Name != null)
                .GroupBy(a => a.offerType.Name)
                .Select(group => group.Key)
                .OrderBy(name => name)
                .ToList());

        private List<string> GetUsedTypeNames() =>
            GetCachedLookup("lookups:used-aqar-types", () => context.Aqars
                .AsNoTracking()
                .Where(a => !a.SoftDelete && a.TypesOfAqar.Name != null)
                .GroupBy(a => a.TypesOfAqar.Name)
                .Select(group => group.Key)
                .OrderBy(name => name)
                .ToList());

        private async Task CleanupFiles(string[] filePaths)
        {
            var deleteTasks = new List<Task>();

            foreach (var path in filePaths)
            {
                if (!string.IsNullOrEmpty(path))
                {
                    deleteTasks.Add(Task.Run(() => DeleteFile(path)));
                }
            }

            await Task.WhenAll(deleteTasks);
        }

        private async Task<string> SaveFile(IFormFile file, string folderPath)
        {
            if (file == null || file.Length == 0)
                return null;

            var allowedExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                ".jpg", ".jpeg", ".png", ".gif", ".webp"
            };
            string extension = Path.GetExtension(file.FileName);
            if (!allowedExtensions.Contains(extension))
            {
                throw new ArgumentException("Invalid image file type.");
            }
            if (file.Length > 15 * 1024 * 1024)
            {
                throw new ArgumentException("Image file is too large.");
            }

            string uploadsFolder = Path.Combine(webHostEnvironment.WebRootPath, folderPath);

            // Create directory if it doesn't exist
            Directory.CreateDirectory(uploadsFolder);

            string uniqueFileName = Guid.NewGuid().ToString() + "_" + Path.GetFileName(file.FileName);
            string filePath = Path.Combine(uploadsFolder, uniqueFileName);

            using (var fileStream = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.None, bufferSize: 4096, useAsync: true))
            {
                await file.CopyToAsync(fileStream);
            }

            return "/" + Path.Combine(folderPath, uniqueFileName).Replace("\\", "/");
        }

        private static void ValidateVideoFile(IFormFile file)
        {
            var allowedExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                ".mp4", ".mov", ".avi", ".webm"
            };
            string extension = Path.GetExtension(file.FileName);
            if (!allowedExtensions.Contains(extension))
            {
                throw new ArgumentException("Invalid video file type.");
            }
            if (file.Length > 500 * 1024 * 1024)
            {
                throw new ArgumentException("Video file is too large.");
            }
        }

        private void DeleteFile(string filePath)
        {
            if (string.IsNullOrEmpty(filePath)) return;

            string fullPath = Path.Combine(webHostEnvironment.WebRootPath, filePath.TrimStart('/'));
            try
            {
                if (System.IO.File.Exists(fullPath))
                {
                    System.IO.File.Delete(fullPath);
                }
            }
            catch
            {
                // Log the error if needed
            }
        }

        [Authorize(Roles = "Admin,Moderator")]
        [RequirePermission("properties", "view")]
        public async Task<IActionResult> AllAqars(int page = 1, int pageSize = 10)
        {
            pageSize = Math.Clamp(pageSize, 5, 50);
            var sharedCatalog = await crmCatalogService.GetDashboardCatalogAsync(HttpContext.RequestAborted);
            if (sharedCatalog?.Properties is not null)
            {
                var sharedRows = sharedCatalog.ToAqars()
                    .OrderByDescending(item => item.IsFeatured)
                    .ThenBy(item => item.TypeRank)
                    .ThenBy(item => item.NoOfAqar)
                    .ToList();
                int sharedTotalItems = sharedRows.Count;
                int sharedTotalPages = (int)Math.Ceiling(sharedTotalItems / (double)pageSize);
                if (page < 1) page = 1;
                if (page > sharedTotalPages) page = sharedTotalPages;
                if (sharedTotalPages == 0) page = 1;

                ViewBag.CurrentPage = page;
                ViewBag.TotalPages = sharedTotalPages;
                ViewBag.PageSize = pageSize;
                ViewBag.TotalItems = sharedTotalItems;
                ViewBag.IsSharedDashboard = true;
                return View(sharedRows
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .ToList());
            }

            var query = context.Aqars
                .AsNoTracking()
                .Include(a => a.state)
                .Include(a => a.offerType)
                .Include(a => a.TypesOfAqar)
                .Where(a => !a.SoftDelete)
                .OrderByDescending(a => a.IsFeatured)
                .ThenBy(a => a.TargetRank)
                .ThenBy(a => a.TypeRank)
                .ThenByDescending(a => a.PostDate)
                .ThenByDescending(a => a.Id);

            int totalItems = query.Count();
            int totalPages = (int)Math.Ceiling(totalItems / (double)pageSize);
            if (page < 1) page = 1;
            if (page > totalPages) page = totalPages;
            if (totalPages == 0) page = 1;

            List<Aqar> AllAqars = query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalItems = totalItems;
            ViewBag.IsSharedDashboard = false;

            return View(AllAqars);
        }

        [Authorize(Roles = "Admin,Moderator")]
        [RequirePermission("properties", "edit")]
        [HttpGet]
        public async Task<IActionResult> UpdateSharedProperty(string sharedId)
        {
            var catalog = await crmCatalogService.GetDashboardCatalogAsync(HttpContext.RequestAborted);
            var property = catalog?.FindProperty(sharedId);
            if (catalog is null || property is null) return NotFound("العقار غير موجود في البيانات المشتركة.");

            PopulateSharedPropertyLookups(catalog, property);
            return View(new SharedPropertyViewModel
            {
                SharedId = property.Id ?? string.Empty,
                NoOfAqar = property.NoOfAqar,
                Title = property.Title ?? $"عقار رقم {property.NoOfAqar}",
                Type = property.Type ?? string.Empty,
                Target = property.Target ?? string.Empty,
                Region = property.Region ?? string.Empty,
                PartnerId = property.PartnerId ?? string.Empty,
                Area = Convert.ToInt32(Math.Round(property.Area)),
                NoOfRooms = property.NoOfRooms,
                NoOfBaths = property.NoOfBaths,
                NoOfHalls = property.NoOfHalls,
                MinPrice = Convert.ToInt32(Math.Round(property.MinPrice)),
                PricePerMeter = Convert.ToInt32(Math.Round(property.PricePerMeter)),
                Description = property.Description ?? string.Empty,
                Benefit = property.Benefit ?? string.Empty,
                ImageUrls = string.Join(Environment.NewLine, property.Images ?? new List<string>()),
                VideoUrl = property.VideoUrl ?? string.Empty,
                LocationImageUrl = property.LocationImageUrl ?? string.Empty,
                Status = property.Status ?? "active",
                IsVisible = property.IsVisible,
                PublishToApp = property.PublishToApp,
                PublishToWeb = property.PublishToWeb,
                IsFeatured = property.Featured || property.IsFeatured,
                SortOrder = property.SortOrder,
                SeoTitle = property.SeoTitle ?? string.Empty,
                SeoDescription = property.SeoDescription ?? string.Empty
            });
        }

        [Authorize(Roles = "Admin,Moderator")]
        [RequirePermission("properties", "edit")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateSharedProperty(SharedPropertyViewModel model)
        {
            var catalog = await crmCatalogService.GetDashboardCatalogAsync(HttpContext.RequestAborted);
            if (!ModelState.IsValid)
            {
                if (catalog is not null) PopulateSharedPropertyLookups(catalog, null);
                return View(model);
            }

            var images = model.ImageUrls
                .Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();
            var result = await crmMirror.UpsertSharedAsync("properties", model.SharedId, new
            {
                noOfAqar = model.NoOfAqar,
                title = model.Title,
                type = model.Type,
                target = model.Target,
                region = model.Region,
                partnerId = model.PartnerId ?? string.Empty,
                area = model.Area,
                noOfRooms = model.NoOfRooms,
                noOfBaths = model.NoOfBaths,
                noOfHalls = model.NoOfHalls,
                description = model.Description ?? string.Empty,
                benefit = model.Benefit ?? string.Empty,
                minPrice = model.MinPrice,
                pricePerMeter = model.PricePerMeter,
                images,
                videoUrl = model.VideoUrl?.Trim() ?? string.Empty,
                locationImageUrl = model.LocationImageUrl?.Trim() ?? string.Empty,
                status = model.Status,
                isVisible = model.IsVisible,
                publishToApp = model.PublishToApp,
                publishToWeb = model.PublishToWeb,
                featured = model.IsFeatured,
                isFeatured = model.IsFeatured,
                sortOrder = model.SortOrder,
                seoTitle = model.SeoTitle ?? string.Empty,
                seoDescription = model.SeoDescription ?? string.Empty
            }, HttpContext.RequestAborted);

            if (!result.Succeeded)
            {
                ModelState.AddModelError("", result.Warning ?? "تعذر حفظ التعديل في البيانات المشتركة.");
                if (catalog is not null) PopulateSharedPropertyLookups(catalog, null);
                return View(model);
            }

            TempData["SuccessMessage"] = "تم تحديث العقار في CRM والويب والموبايل.";
            return RedirectToAction(nameof(AllAqars));
        }

        [Authorize(Roles = "Admin,Moderator")]
        [RequirePermission("properties", "edit")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateSharedPropertyRank(
            string sharedId,
            int noOfAqar,
            int sortOrder,
            bool isFeatured)
        {
            var result = await crmMirror.UpsertSharedAsync("properties", sharedId, new
            {
                noOfAqar,
                sortOrder = Math.Max(0, sortOrder),
                featured = isFeatured,
                isFeatured
            }, HttpContext.RequestAborted);
            TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] =
                result.Succeeded
                    ? "تم تحديث الترتيب في جميع الواجهات."
                    : result.Warning ?? "تعذر تحديث الترتيب المشترك.";
            return RedirectToAction(nameof(AllAqars));
        }

        [Authorize(Roles = "Admin,Moderator")]
        [RequirePermission("properties", "delete")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteSharedProperty(
            string sharedId,
            int noOfAqar)
        {
            var result = await crmMirror.DeleteSharedAsync(
                "properties",
                sharedId,
                new { noOfAqar },
                HttpContext.RequestAborted);
            if (result.Succeeded)
            {
                // SQL is now only a web-side cache/legacy store. Remove its matching row
                // too so a future emergency fallback cannot resurrect the deleted item.
                var local = await context.Aqars.FirstOrDefaultAsync(
                    item => !item.SoftDelete && item.NoOfAqar == noOfAqar,
                    HttpContext.RequestAborted);
                if (local is not null)
                {
                    local.SoftDelete = true;
                    await context.SaveChangesAsync(HttpContext.RequestAborted);
                }
                TempData["SuccessMessage"] = "تم حذف العقار من CRM والويب والموبايل.";
            }
            else
            {
                TempData["ErrorMessage"] = result.Warning ?? "تعذر حذف العقار المشترك.";
            }
            return RedirectToAction(nameof(AllAqars));
        }

        private void PopulateSharedPropertyLookups(CrmCatalog catalog, CrmProperty? property)
        {
            static IEnumerable<SelectListItem> Items(
                IEnumerable<CrmLookup>? rows,
                string? selected,
                bool allowEmpty = false)
            {
                var result = (rows ?? Enumerable.Empty<CrmLookup>())
                    .Where(item => !string.IsNullOrWhiteSpace(item.Id))
                    .OrderBy(item => item.Order)
                    .Select(item => new SelectListItem(
                        item.Name ?? item.Id ?? string.Empty,
                        item.Id,
                        string.Equals(item.Id, selected, StringComparison.Ordinal)))
                    .ToList();
                if (allowEmpty)
                {
                    result.Insert(0, new SelectListItem("بدون شريك", "", string.IsNullOrWhiteSpace(selected)));
                }
                return result;
            }

            ViewBag.SharedTypes = Items(catalog.Types, property?.Type);
            ViewBag.SharedTargets = Items(catalog.Targets, property?.Target);
            ViewBag.SharedRegions = Items(catalog.Regions, property?.Region);
            ViewBag.SharedPartners = Items(catalog.Partners, property?.PartnerId, true);
        }

        [Authorize(Roles = "Admin,Moderator")]
        [HttpGet]
        public IActionResult ConfirmDelete(int AqarId)
        {
            var aqarToDelete = aqar.GetById(AqarId);
            if (aqarToDelete == null) return NotFound();

            return View("ConfirmDelete", aqarToDelete);
        }

        [Authorize(Roles = "Admin,Moderator")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequirePermission("properties", "delete")]
        public async Task<IActionResult> Delete(int AqarId)
        {
            try
            {
                var removed = aqar.GetById(AqarId);
                if (removed == null) return NotFound();
                aqar.Delete(AqarId);
                aqar.Save();
                await PublishPropertyDeleteAsync(removed);
                return RedirectToAction("AllAqars");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error deleting Aqar");
                return RedirectToAction("Error", "Home");
            }
        }

        [Authorize(Roles = "Admin")]
        public IActionResult ConfirmHardDelete(int AqarId)
        {
            var aqarToDelete = aqar.GetById(AqarId);
            if (aqarToDelete == null) return NotFound();

            return View("ConfirmHardDelete", aqarToDelete);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequirePermission("properties", "delete")]
        public async Task<IActionResult> HardDelete(int AqarId)
        {
            try
            {
                var removed = aqar.GetById(AqarId);
                if (removed == null) return NotFound();
                aqar.HardDelete(AqarId);
                aqar.Save();
                await PublishPropertyDeleteAsync(removed);
                return RedirectToAction("AllAqars");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error deleting Aqar");
                return RedirectToAction("Error", "Home");
            }
        }

        [Authorize(Roles = "Admin,Moderator")]
        public IActionResult UserOrders()
        {
            string userId = userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            List<UserOrdersViewModel> allUserOrders = context.AqarUsers
                .AsNoTracking()
                .Where(offer => offer.UserId == userId)
                .OrderByDescending(offer => offer.Time)
                .Join(
                    context.Aqars.AsNoTracking().Where(aqarData => !aqarData.SoftDelete),
                    offer => offer.AqarId,
                    aqarData => aqarData.Id,
                    (offer, aqarData) => new UserOrdersViewModel
                    {
                        UserId = userId,
                        UserOffer = offer.PriceOffer,
                        AqarId = offer.AqarId,
                        Target = aqarData.Target,
                        Area = aqarData.Area,
                        Region = aqarData.Region,
                        NoOfRooms = aqarData.NoOfRooms,
                        NOOfBaths = aqarData.NOOfBaths,
                        NoOfHalls = aqarData.NoOfHalls,
                        Description = aqarData.Description,
                        Image1 = aqarData.Image1,
                        Image2 = aqarData.Image2,
                        Image3 = aqarData.Image3,
                        Image4 = aqarData.Image4,
                        Image5 = aqarData.Image5,
                        EndDate = aqarData.EndDate,
                        Price = aqarData.Price
                    })
                .Take(10)
                .ToList();

            // 💬 If no orders found
            if (!allUserOrders.Any())
            {
                ViewBag.ShowEmptyMessage = true;
            }

            return View(allUserOrders);
        }

        //*********************************************************************************
        [HttpGet]
        [Authorize(Roles = "Admin,Moderator")]
        public IActionResult UpdateAqar(int AqarId)
        {
            var aqarEntity = aqar.GetById(AqarId);
            if (aqarEntity == null || aqarEntity.SoftDelete)
            {
                return NotFound("العقار غير موجود أو تم حذفه");
            }

            try
            {
                PopulateUpdateAqarLookups(aqarEntity.Type, aqarEntity.OfferType, aqarEntity.State, aqarEntity.PartnerId, aqarEntity.Target, aqarEntity.Region);

                var viewModel = new UpdateAqarViewModel
                {
                    Id = aqarEntity.Id,
                    Type = aqarEntity.Type,
                    OfferType = aqarEntity.OfferType,
                    PartnerId = aqarEntity.PartnerId,
                    Target = aqarEntity.Target,
                    Area = aqarEntity.Area,
                    Region = aqarEntity.Region,
                    NoOfRooms = aqarEntity.NoOfRooms,
                    NOOfBaths = aqarEntity.NOOfBaths,
                    NoOfHalls = aqarEntity.NoOfHalls,
                    Description = ToEditableText(aqarEntity.Description),
                    State = aqarEntity.State,
                    EndDate = aqarEntity.EndDate,
                    Price = aqarEntity.Price,
                    IsFeatured = aqarEntity.IsFeatured,
                    TypeRank = aqarEntity.TypeRank,
                    TargetRank = aqarEntity.TargetRank,
                    RegionRank = aqarEntity.RegionRank,

                    CurrentImage1 = aqarEntity.Image1,
                    CurrentImage2 = aqarEntity.Image2,
                    CurrentImage3 = aqarEntity.Image3,
                    CurrentImage4 = aqarEntity.Image4,
                    CurrentImage5 = aqarEntity.Image5,
                    CurrentImage6 = aqarEntity.Image6,
                    CurrentImage7 = aqarEntity.Image7,
                    CurrentImage8 = aqarEntity.Image8,
                    CurrentVideoFile = aqarEntity.VideoFile
                };

                return View(viewModel);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error loading update form for AqarId: {AqarId}", AqarId);
                ModelState.AddModelError("", "حدث خطأ أثناء تحميل بيانات العقار");
                return RedirectToAction("AllAqars");
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Moderator")]
        [RequirePermission("properties", "edit")]
        public async Task<IActionResult> UpdateAqar(UpdateAqarViewModel model)
        {
            string[] savedImagePaths = new string[8];
            string videoPath = null;

            if (!ModelState.IsValid)
            {
                PopulateUpdateAqarLookups(model.Type, model.OfferType, model.State, model.PartnerId, model.Target, model.Region);
                return View(model);
            }

            bool saveFailed = false;
            Aqar data = new Aqar();

            try
            {
                var imageUploads = new (int Index, IFormFile File)[]
                {
                    (0, model.Image1),
                    (1, model.Image2),
                    (2, model.Image3),
                    (3, model.Image4),
                    (4, model.Image5),
                    (5, model.Image6),
                    (6, model.Image7),
                    (7, model.Image8)
                };

                var saveTasks = imageUploads
                    .Where(item => item.File != null)
                    .Select(async item => (item.Index, Path: await SaveFile(item.File, "photos/AqarImages")))
                    .ToList();

                foreach (var savedImage in await Task.WhenAll(saveTasks))
                {
                    savedImagePaths[savedImage.Index] = savedImage.Path;
                }

                // Save video file
                if (model.VideoFile != null && model.VideoFile.Length > 0)
                {
                    ValidateVideoFile(model.VideoFile);
                    string uniqueFileName = Guid.NewGuid().ToString() + "_" + Path.GetFileName(model.VideoFile.FileName);

                    videoPath = Path.Combine("uploads/videos", uniqueFileName); // Relative path
                                                                                //videoPath = Path.Combine("/uploads/videos/", Guid.NewGuid().ToString() + "_" + AqarData.VideoFile.FileName);
                    var fullPath = Path.Combine(webHostEnvironment.WebRootPath, videoPath);

                    Directory.CreateDirectory(Path.GetDirectoryName(fullPath)); // Ensure directory exists
                    using (var stream = new FileStream(fullPath, FileMode.Create))
                    {
                        await model.VideoFile.CopyToAsync(stream);
                    }
                }

                var entity = aqar.GetById(model.Id);
                if (entity == null)
                {
                    return NotFound("العقار غير موجود.");
                }

                // Map selected Integers to the entity
                entity.Type = model.Type;           // ✅ This is now int → int
                entity.OfferType = model.OfferType; // ✅ Same
                entity.State = model.State;
                entity.PartnerId = model.PartnerId;

                entity.Target = model.Target;
                entity.Area = model.Area;
                entity.Region = model.Region;
                entity.NoOfRooms = model.NoOfRooms;
                entity.NOOfBaths = model.NOOfBaths;
                entity.NoOfHalls = model.NoOfHalls;
                entity.Description = model.Description;
                entity.EndDate = model.EndDate;
                entity.Price = model.Price;
                entity.IsFeatured = model.IsFeatured;
                entity.TypeRank = model.TypeRank;
                entity.TargetRank = model.TargetRank;
                entity.RegionRank = model.RegionRank;
                entity.EndDate = entity.EndDate;
                entity.PostDate = entity.PostDate;
                if (!string.IsNullOrEmpty(videoPath))
                {
                    entity.VideoFile = videoPath;
                }
                                              // Added timestamp
                if (!string.IsNullOrEmpty(savedImagePaths[0])) entity.Image1 = savedImagePaths[0];
                if (!string.IsNullOrEmpty(savedImagePaths[1])) entity.Image2 = savedImagePaths[1];
                if (!string.IsNullOrEmpty(savedImagePaths[2])) entity.Image3 = savedImagePaths[2];
                if (!string.IsNullOrEmpty(savedImagePaths[3])) entity.Image4 = savedImagePaths[3];
                if (!string.IsNullOrEmpty(savedImagePaths[4])) entity.Image5 = savedImagePaths[4];
                if (!string.IsNullOrEmpty(savedImagePaths[5])) entity.Image6 = savedImagePaths[5];
                if (!string.IsNullOrEmpty(savedImagePaths[6])) entity.Image7 = savedImagePaths[6];
                if (!string.IsNullOrEmpty(savedImagePaths[7])) entity.Image8 = savedImagePaths[7];

                // Save changes
                aqar.Update(entity);
                aqar.Save();
                await PublishPropertyAsync(entity);

                return RedirectToAction("AllAqars");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error updating Aqar with ID {AqarId}", model.Id);
                ModelState.AddModelError("", "فشل في تحديث العقار. من فضلك حاول مجددًا.");

                foreach (var path in savedImagePaths)
                {
                    if (!string.IsNullOrEmpty(path)) DeleteFile(path);
                }

                if (!string.IsNullOrEmpty(videoPath)) DeleteFile(videoPath);

                PopulateUpdateAqarLookups(model.Type, model.OfferType, model.State, model.PartnerId, model.Target, model.Region);
                return View(model);
            }
        }

        private async Task PublishPropertyAsync(Aqar property)
        {
            var typeName = types.GetAll().FirstOrDefault(item => item.Id == property.Type)?.Name ?? string.Empty;
            var partnerName = property.PartnerId.HasValue
                ? partners.GetById(property.PartnerId.Value)?.CompanyName
                    ?? partners.GetById(property.PartnerId.Value)?.Name
                    ?? string.Empty
                : string.Empty;
            var stateName = property.State.HasValue
                ? state.GetAll().FirstOrDefault(item => item.Id == property.State)?.Name
                : string.Empty;

            var images = new[]
            {
                property.Image1, property.Image2, property.Image3, property.Image4,
                property.Image5, property.Image6, property.Image7, property.Image8
            }
                .Where(value => !string.IsNullOrWhiteSpace(value))
                .Select(value => AbsolutePublicUrl(value!))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();

            var result = await crmMirror.UpsertAsync("properties", property.Id, new
            {
                noOfAqar = property.NoOfAqar,
                title = $"عقار رقم {property.NoOfAqar}",
                typeName,
                targetName = property.Target,
                regionName = property.Region,
                partnerName,
                area = property.Area,
                noOfRooms = property.NoOfRooms,
                noOfBaths = property.NOOfBaths,
                noOfHalls = property.NoOfHalls,
                description = property.Description ?? string.Empty,
                benefit = property.Benefit ?? string.Empty,
                minPrice = property.Price,
                pricePerMeter = property.MeterPrice ?? 0,
                images,
                videoUrl = string.IsNullOrWhiteSpace(property.VideoFile)
                    ? string.Empty
                    : AbsolutePublicUrl(property.VideoFile),
                locationImageUrl = string.Empty,
                status = SharedPropertyStatus(stateName),
                isVisible = !property.SoftDelete,
                publishToApp = true,
                publishToWeb = true,
                isFeatured = property.IsFeatured,
                featured = property.IsFeatured,
                sortOrder = Math.Max(0, property.TargetRank),
                seoTitle = $"عقار رقم {property.NoOfAqar}",
                seoDescription = property.Description ?? string.Empty
            });

            if (result.Warning is not null) TempData["CrmMirrorWarning"] = result.Warning;
        }

        private async Task PublishPropertyDeleteAsync(Aqar property)
        {
            var result = await crmMirror.DeleteAsync(
                "properties",
                property.Id,
                new { noOfAqar = property.NoOfAqar, title = $"عقار رقم {property.NoOfAqar}" });
            if (result.Warning is not null) TempData["CrmMirrorWarning"] = result.Warning;
        }

        private string AbsolutePublicUrl(string value)
        {
            if (Uri.TryCreate(value, UriKind.Absolute, out var absolute)) return absolute.ToString();
            var path = value.Replace('\\', '/').TrimStart('/');
            return $"{Request.Scheme}://{Request.Host}{Request.PathBase}/{path}";
        }

        private static string SharedPropertyStatus(string? value)
        {
            var normalized = (value ?? string.Empty).Trim().ToLowerInvariant();
            if (normalized.Contains("sold") || normalized.Contains("مباع") || normalized.Contains("تم البيع")) return "sold";
            if (normalized.Contains("reserved") || normalized.Contains("محجوز") || normalized.Contains("غير متاح")) return "reserved";
            if (normalized.Contains("hidden") || normalized.Contains("مخفي")) return "hidden";
            return "active";
        }

        private static string ToEditableText(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return string.Empty;
            }

            string decoded = WebUtility.HtmlDecode(value);
            decoded = Regex.Replace(decoded, "<br\\s*/?>", "\n", RegexOptions.IgnoreCase);
            decoded = Regex.Replace(decoded, "</p\\s*>", "\n", RegexOptions.IgnoreCase);
            decoded = Regex.Replace(decoded, "<.*?>", string.Empty);
            return WebUtility.HtmlDecode(decoded).Trim();
        }
    }
}
