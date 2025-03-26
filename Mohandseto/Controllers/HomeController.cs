using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Mohandseto.Models;

namespace Mohandseto.Controllers;

public class HomeController : Controller
{
    private readonly ILogger<HomeController> _logger;

    public HomeController(ILogger<HomeController> logger)
    {
        _logger = logger;
    }

    public IActionResult Index()
    {
        return View();
    }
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
    public IActionResult PropertyGrid()
    {
        return View();
    }
    public IActionResult PropertySingle()
    {
        return View();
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