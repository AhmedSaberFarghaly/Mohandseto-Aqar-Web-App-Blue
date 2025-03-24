using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Mohandseto.Models;
using Mohandseto.Repository.ProductsRepository;

namespace Mohandseto.Controllers
{
    [Authorize]
    public class ProductController : Controller
    {
        private readonly IProductsRepository products;

        public ProductController(IProductsRepository products)
        {
            this.products = products;
        }
        public IActionResult Index()
        {
            List<Products> AllProducts = products.GetAll(); 
            return View(AllProducts);
        }
    }
}
