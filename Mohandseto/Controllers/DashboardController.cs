using Microsoft.AspNetCore.Mvc;

namespace Mohandseto.Controllers
{
    public class DashboardController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
