using System.Diagnostics;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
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

    public HomeController(ILogger<HomeController> logger,
                            IAqarRepository Aqars,
                            Context context,
                            IOfferTypeRepository offertypes,
                            ITypesOfAqarRepository typeofaqar,
                            IMemoryCache cache)
    {
        _logger = logger;
        this.Aqars = Aqars;
        this.context = context;
        this.offertypes = offertypes;
        this.typeofaqar = typeofaqar;
        this.cache = cache;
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
                    .Where(a => !a.SoftDelete)
                    .OrderByDescending(a => a.PostDate)
                    .Take(6)
                    .ToList();
            }) ?? new List<Aqar>();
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
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unable to load search dropdown data.");
            ViewBag.OfferTypes = new SelectList(new[] { "All" });
            ViewBag.TypeOfAqars = new SelectList(new[] { "All" });
        }
    }





    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
