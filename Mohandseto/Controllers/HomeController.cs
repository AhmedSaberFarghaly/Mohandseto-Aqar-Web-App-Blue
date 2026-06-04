using System.Diagnostics;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Mohandseto.Models;
using Mohandseto.Repository.AqarRepository;
using Mohandseto.Repository.OffertypeRepository;
using Mohandseto.Repository.TypesofAqarRepository;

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

    public HomeController(ILogger<HomeController> logger,
                            IAqarRepository Aqars,
                            Context context,
                            IOfferTypeRepository offertypes,
                            ITypesOfAqarRepository typeofaqar,
                            IMemoryCache cache,
                            IWebHostEnvironment environment)
    {
        _logger = logger;
        this.Aqars = Aqars;
        this.context = context;
        this.offertypes = offertypes;
        this.typeofaqar = typeofaqar;
        this.cache = cache;
        this.environment = environment;
    }

    //public IActionResult Index()
    //{
    //    ViewData["Aqars"] = Aqars.GetAll();
    //    return View();
    //}
    public IActionResult Index()
    {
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

            ViewData["AdSlides"] = cache.GetOrCreate("home:ad-slides", entry =>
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
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unable to load home page properties.");
            ViewData["Aqars"] = new List<Aqar>();
        }

        PopulateDropdowns();

        return View();
    }
    public IActionResult About()
    {
        PopulateDropdowns();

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
        PopulateDropdowns();

        return View();
    }

    public IActionResult SadatMaps()
    {
        var maps = context.SadatMaps
            .AsNoTracking()
            .Where(item => !item.SoftDelete && item.IsActive)
            .OrderBy(item => item.DisplayOrder)
            .ThenBy(item => item.RegionName)
            .ToList();

        PopulateDropdowns();

        return View(maps);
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
