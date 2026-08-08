using System.Diagnostics;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using System.Net.Http.Headers;
using Mohandseto.Models;
using Mohandseto.Repository.AqarRepository;
using Mohandseto.Repository.OffertypeRepository;
using Mohandseto.Repository.TypesofAqarRepository;
using Mohandseto.Services;

namespace Mohandseto.Controllers;

public class HomeController : Controller
{
    private readonly ILogger<HomeController> _logger;
    private readonly IAqarRepository Aqars;
    private readonly Context context;
    private readonly IOfferTypeRepository offertypes;
    private readonly ITypesOfAqarRepository typeofaqar;
    private readonly IMemoryCache cache;
    private readonly IWebHostEnvironment environment;
    private readonly CrmCatalogService crmCatalogService;
    private readonly IHttpClientFactory httpClientFactory;

    public HomeController(ILogger<HomeController> logger,
                            IAqarRepository Aqars,
                            Context context,
                            IOfferTypeRepository offertypes,
                            ITypesOfAqarRepository typeofaqar,
                            IMemoryCache cache,
                            IWebHostEnvironment environment,
                            CrmCatalogService crmCatalogService,
                            IHttpClientFactory httpClientFactory)
    {
        _logger = logger;
        this.Aqars = Aqars;
        this.context = context;
        this.offertypes = offertypes;
        this.typeofaqar = typeofaqar;
        this.cache = cache;
        this.environment = environment;
        this.crmCatalogService = crmCatalogService;
        this.httpClientFactory = httpClientFactory;
    }

    //public IActionResult Index()
    //{
    //    ViewData["Aqars"] = Aqars.GetAll();
    //    return View();
    //}
    public async Task<IActionResult> Index()
    {
        var crmCatalog = await crmCatalogService.GetCatalogAsync(HttpContext.RequestAborted);
        if (crmCatalog is not null)
        {
            // The featured flag is applied while the catalogue is projected, so the shared
            // list is never mutated per request.
            ViewData["Aqars"] = crmCatalog.ToAqars()
                .OrderByDescending(item => item.IsFeatured)
                .ThenBy(item => item.TypeRank)
                .ToList();
            // A reachable CRM with no main slides yet must not blank out a slider that
            // still has slides added locally through the dashboard — those only reach
            // the CRM once its own publish step succeeds, so this keeps them visible in
            // the meantime instead of the site looking broken.
            var crmMainSlides = (crmCatalog.Slides ?? new List<CrmSlide>())
                .Where(slide => slide.Placement != "side")
                .OrderBy(slide => slide.Order)
                .Take(8)
                .Select(slide => new AdSlide
                {
                    Title = slide.Title ?? string.Empty,
                    Subtitle = slide.Description,
                    ImageUrl = slide.ImageUrl ?? string.Empty,
                    LinkUrl = SlideLink(slide),
                    DisplayOrder = slide.Order,
                    IsActive = true
                })
                .ToList();
            ViewData["AdSlides"] = crmMainSlides.Count > 0 ? crmMainSlides : GetLocalAdSlides();
            ViewData["SideSlides"] = (crmCatalog.SideSlides ?? crmCatalog.Slides?.Where(slide => slide.Placement == "side").ToList() ?? new List<CrmSlide>())
                .OrderBy(slide => slide.Order)
                .Take(8)
                .ToList();
            ViewData["CrmOffers"] = (crmCatalog.Offers ?? new List<CrmSlide>())
                .OrderBy(item => item.Order)
                .ToList();
            ViewData["CrmCategories"] = (crmCatalog.Categories ?? new List<CrmLookup>())
                .OrderBy(item => item.Order)
                .ToList();
            ViewData["CrmPropertyTypes"] = (crmCatalog.Types ?? new List<CrmLookup>())
                .OrderBy(item => item.Order)
                .ToList();
            ViewData["CrmSupplies"] = (crmCatalog.Supplies ?? new List<CrmSupply>())
                .OrderBy(item => item.Order)
                .ToList();
            var crmMapsList = (crmCatalog.Maps ?? new List<CrmMap>())
                .OrderBy(item => item.Order)
                .ToList();
            ViewData["CrmMaps"] = crmMapsList.Count > 0 ? crmMapsList : GetLocalMapsAsCrmMaps();
            ViewData["CrmSettings"] = crmCatalog.Settings ?? new CrmPublicSettings();
            ViewData["CrmExperience"] = crmCatalog.Experience;
            ViewBag.CatalogSource = "crm";
            return View();
        }

        try
        {
            ViewData["Aqars"] = cache.GetOrCreate("home:latest-aqars", entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(2);

                return context.Aqars
                    .AsNoTracking()
                    .Include(a => a.offerType)
                    .Include(a => a.TypesOfAqar)
                    .Include(a => a.state)
                    .Where(a => !a.SoftDelete)
                    .OrderByDescending(a => a.IsFeatured)
                    .ThenBy(a => a.TargetRank)
                    .ThenByDescending(a => a.PostDate)
                    .Take(18)
                    .ToList();
            }) ?? new List<Aqar>();

            ViewData["AdSlides"] = GetLocalAdSlides();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unable to load home page properties.");
            ViewData["Aqars"] = new List<Aqar>();
        }

        PopulateDropdowns();

        return View();
    }

    private List<CrmMap> GetLocalMapsAsCrmMaps() =>
        context.SadatMaps
            .AsNoTracking()
            .Where(item => !item.SoftDelete && item.IsActive)
            .OrderBy(item => item.DisplayOrder)
            .ThenBy(item => item.RegionName)
            .Select(item => new CrmMap
            {
                Id = item.Id.ToString(),
                Name = string.IsNullOrWhiteSpace(item.Title) ? item.RegionName : item.Title,
                FileName = item.OriginalFileName,
                FileUrl = item.FilePath,
                FileSizeBytes = item.FileSize,
                Order = item.DisplayOrder
            })
            .ToList();

    private List<AdSlide> GetLocalAdSlides() =>
        cache.GetOrCreate("home:ad-slides", entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(2);

            return context.AdSlides
                .AsNoTracking()
                .Where(slide => !slide.SoftDelete && slide.IsActive)
                .OrderBy(slide => slide.DisplayOrder)
                .ThenByDescending(slide => slide.Id)
                .Take(8)
                .ToList();
        }) ?? new List<AdSlide>();

    public IActionResult About()
    {
        return View();
    }
    public IActionResult AgentSingle()
    {
        return View();
    }
    public IActionResult AgentsGrid()
    {
        return View();
    }
    public IActionResult BlogGrid()
    {
        return View();
    }
    public IActionResult Contact()
    {
        return View();
    }

    public async Task<IActionResult> SadatMaps()
    {
        var catalog = await crmCatalogService.GetCatalogAsync(HttpContext.RequestAborted);
        if (catalog?.Maps is not null)
        {
            return View(catalog.Maps.OrderBy(item => item.Order).ToList());
        }

        var maps = context.SadatMaps
            .AsNoTracking()
            .Where(item => !item.SoftDelete && item.IsActive)
            .OrderBy(item => item.DisplayOrder)
            .ThenBy(item => item.RegionName)
            .ToList();

        PopulateDropdowns();

        return View(maps.Select(item => new CrmMap
        {
            Id = item.Id.ToString(),
            Name = string.IsNullOrWhiteSpace(item.Title) ? item.RegionName : item.Title,
            FileName = item.OriginalFileName,
            FileUrl = item.FilePath,
            FileSizeBytes = item.FileSize,
            Order = item.DisplayOrder
        }).ToList());
    }

    [HttpGet]
    public Task<IActionResult> OpenSadatMap(string id) =>
        ServeSadatMapAsync(id, download: false);

    [HttpGet]
    public Task<IActionResult> DownloadSadatMap(string id) =>
        ServeSadatMapAsync(id, download: true);

    private async Task<IActionResult> ServeSadatMapAsync(string id, bool download)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return NotFound();
        }

        var map = await FindSadatMapAsync(id);
        if (map is null || string.IsNullOrWhiteSpace(map.FileUrl))
        {
            return NotFound();
        }

        try
        {
            byte[] fileBytes;
            string contentType;

            if (Uri.TryCreate(map.FileUrl, UriKind.Absolute, out var remoteUri))
            {
                if (remoteUri.Scheme is not ("http" or "https"))
                {
                    return BadRequest();
                }

                var client = httpClientFactory.CreateClient();
                client.Timeout = TimeSpan.FromSeconds(30);
                using var response = await client.GetAsync(
                    remoteUri,
                    HttpCompletionOption.ResponseHeadersRead,
                    HttpContext.RequestAborted);
                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning(
                        "Map {MapId} returned status {Status}",
                        id,
                        (int)response.StatusCode);
                    return StatusCode(StatusCodes.Status502BadGateway);
                }

                contentType = response.Content.Headers.ContentType?.MediaType
                    ?? "application/pdf";
                fileBytes = await response.Content.ReadAsByteArrayAsync(
                    HttpContext.RequestAborted);
            }
            else
            {
                var relativePath = map.FileUrl.TrimStart('~', '/', '\\')
                    .Replace('/', Path.DirectorySeparatorChar);
                var fullPath = Path.GetFullPath(
                    Path.Combine(environment.WebRootPath, relativePath));
                var webRoot = Path.GetFullPath(environment.WebRootPath)
                    .TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
                if (!fullPath.StartsWith(webRoot, StringComparison.OrdinalIgnoreCase) ||
                    !System.IO.File.Exists(fullPath))
                {
                    return NotFound();
                }

                fileBytes = await System.IO.File.ReadAllBytesAsync(
                    fullPath,
                    HttpContext.RequestAborted);
                contentType = "application/pdf";
            }

            var fileName = SafeMapFileName(map);
            var disposition = new ContentDispositionHeaderValue(
                download ? "attachment" : "inline")
            {
                FileNameStar = fileName
            };
            Response.Headers.ContentDisposition = disposition.ToString();
            Response.Headers.XContentTypeOptions = "nosniff";
            Response.Headers.CacheControl = "public,max-age=900";
            return File(fileBytes, contentType);
        }
        catch (OperationCanceledException) when (HttpContext.RequestAborted.IsCancellationRequested)
        {
            return new EmptyResult();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unable to serve Sadat map {MapId}", id);
            return StatusCode(StatusCodes.Status502BadGateway);
        }
    }

    private async Task<CrmMap?> FindSadatMapAsync(string id)
    {
        var catalog = await crmCatalogService.GetCatalogAsync(
            HttpContext.RequestAborted);
        var crmMap = catalog?.Maps?.FirstOrDefault(item =>
            string.Equals(item.Id, id, StringComparison.OrdinalIgnoreCase));
        if (crmMap is not null)
        {
            return crmMap;
        }

        if (!int.TryParse(id, out var localId))
        {
            return null;
        }

        return await context.SadatMaps
            .AsNoTracking()
            .Where(item => item.Id == localId && !item.SoftDelete && item.IsActive)
            .Select(item => new CrmMap
            {
                Id = item.Id.ToString(),
                Name = string.IsNullOrWhiteSpace(item.Title) ? item.RegionName : item.Title,
                FileName = item.OriginalFileName,
                FileUrl = item.FilePath,
                FileSizeBytes = item.FileSize,
                Order = item.DisplayOrder
            })
            .FirstOrDefaultAsync(HttpContext.RequestAborted);
    }

    private static string SafeMapFileName(CrmMap map)
    {
        var fileName = Path.GetFileName(map.FileName);
        if (string.IsNullOrWhiteSpace(fileName))
        {
            var safeName = string.Concat((map.Name ?? "sadat-map")
                .Where(character => !Path.GetInvalidFileNameChars().Contains(character)))
                .Trim();
            fileName = $"{(string.IsNullOrWhiteSpace(safeName) ? "sadat-map" : safeName)}.pdf";
        }
        else if (!fileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
        {
            fileName += ".pdf";
        }

        return fileName.Replace("\r", string.Empty).Replace("\n", string.Empty);
    }

    public async Task<IActionResult> Supplies()
    {
        var catalog = await crmCatalogService.GetCatalogAsync(HttpContext.RequestAborted);
        ViewBag.Categories = catalog?.Categories ?? new List<CrmLookup>();
        ViewBag.Units = catalog?.Units ?? new List<CrmLookup>();
        return View((catalog?.Supplies ?? new List<CrmSupply>())
            .OrderBy(item => item.Order)
            .ToList());
    }

    public async Task<IActionResult> Offers()
    {
        var catalog = await crmCatalogService.GetCatalogAsync(HttpContext.RequestAborted);
        return View((catalog?.Offers ?? new List<CrmSlide>())
            .OrderBy(item => item.Order)
            .ToList());
    }

    public IActionResult PropertyGrid()
    {
        return View();
    }
    public IActionResult PropertySingle()
    {
        return View();
    }

    private void PopulateDropdowns()
    {
        try
        {
            var offerTypes = cache.GetOrCreate("lookups:offer-types", entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10);

                return context.OfferType
                    .AsNoTracking()
                    .Select(o => o.Name)
                    .ToList();
            }) ?? new List<string>();

            ViewBag.OfferTypes = new SelectList(offerTypes.Prepend("All"));

            var typeOfAqars = cache.GetOrCreate("lookups:aqar-types", entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10);

                return context.TypesOfAqar
                    .AsNoTracking()
                    .Select(t => t.Name)
                    .ToList();
            }) ?? new List<string>();

            ViewBag.TypeOfAqars = new SelectList(typeOfAqars.Prepend("All"));

            var targets = cache.GetOrCreate("lookups:aqar-targets", entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10);

                var values = context.AqarTargets
                    .AsNoTracking()
                    .Where(item => !item.SoftDelete)
                    .OrderBy(item => item.DisplayOrder)
                    .ThenBy(item => item.Name)
                    .Select(item => item.Name)
                    .ToList();

                return values.Any()
                    ? values
                    : context.Aqars.AsNoTracking()
                        .Where(item => !item.SoftDelete && item.Target != null && item.Target != "")
                        .Select(item => item.Target)
                        .Distinct()
                        .OrderBy(item => item)
                        .ToList();
            }) ?? new List<string>();

            ViewBag.Targets = new SelectList(targets);

            var regions = cache.GetOrCreate("lookups:aqar-regions", entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10);

                var values = context.AqarRegions
                    .AsNoTracking()
                    .Where(item => !item.SoftDelete)
                    .OrderBy(item => item.DisplayOrder)
                    .ThenBy(item => item.Name)
                    .Select(item => item.Name)
                    .ToList();

                return values.Any()
                    ? values
                    : context.Aqars.AsNoTracking()
                        .Where(item => !item.SoftDelete && item.Region != null && item.Region != "")
                        .Select(item => item.Region)
                        .Distinct()
                        .OrderBy(item => item)
                        .ToList();
            }) ?? new List<string>();

            ViewBag.Regions = new SelectList(regions);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unable to load search dropdown data.");
            ViewBag.OfferTypes = new SelectList(new[] { "All" });
            ViewBag.TypeOfAqars = new SelectList(new[] { "All" });
            ViewBag.Targets = new SelectList(new[] { "All" });
            ViewBag.Regions = new SelectList(new[] { "All" });
        }
    }

    private string? SlideLink(CrmSlide slide)
    {
        if (string.Equals(slide.TargetType, "url", StringComparison.OrdinalIgnoreCase))
        {
            return slide.TargetUrl;
        }
        if (string.Equals(slide.TargetType, "property", StringComparison.OrdinalIgnoreCase) &&
            !string.IsNullOrWhiteSpace(slide.TargetId))
        {
            return Url.Action("Details", "Aqar", new { catalogId = slide.TargetId });
        }
        return Url.Action("AqarSell", "Aqar");
    }





    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error(int? statusCode = null)
    {
        var exceptionFeature = HttpContext.Features.Get<IExceptionHandlerFeature>();
        var statusFeature = HttpContext.Features.Get<IStatusCodeReExecuteFeature>();
        var message = exceptionFeature?.Error.Message;

        if (string.IsNullOrWhiteSpace(message))
        {
            message = statusCode switch
            {
                404 => "الصفحة المطلوبة غير موجودة أو تم تغيير رابطها.",
                403 => "ليس لديك صلاحية كافية لفتح هذه الصفحة.",
                401 => "يجب تسجيل الدخول أولاً لفتح هذه الصفحة.",
                429 => "تم إرسال طلبات كثيرة في وقت قصير. حاول مرة أخرى بعد قليل.",
                _ => "حدث خطأ غير متوقع أثناء تنفيذ الطلب."
            };
        }

        if (!environment.IsDevelopment() && exceptionFeature?.Error != null)
        {
            message = "حدث خطأ داخلي. تم تسجيل التفاصيل للمراجعة.";
        }

        return View(new ErrorViewModel
        {
            RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier,
            StatusCode = statusCode ?? HttpContext.Response.StatusCode,
            ErrorMessage = message,
            Path = statusFeature?.OriginalPath ?? HttpContext.Request.Path
        });
    }
}
