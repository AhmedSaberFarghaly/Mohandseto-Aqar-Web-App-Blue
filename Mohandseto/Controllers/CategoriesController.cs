using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Mohandseto.Models;
using Mohandseto.Repository.CategoriesRepository;

namespace Mohandseto.Controllers
{
    [Authorize]
    public class CategoriesController : Controller
    {
        private readonly ICategoriesRepository categories;

        public CategoriesController(ICategoriesRepository categories)
        {
            this.categories = categories;
        }

        public IActionResult Index()
        {
            List<Categories> Allcategories = categories.GetAll();
            return View(Allcategories);
        }
    }
}