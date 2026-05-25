using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Mohandseto.Models;
using Mohandseto.Repository.ProductsRepository;

namespace Mohandseto.Controllers
{
    [Authorize]
    public class ProductController : Controller
    {
        private readonly IProductsRepository products;
        private readonly Context context;

        public ProductController(IProductsRepository products, Context context)
        {
            this.products = products;
            this.context = context;
        }

        public IActionResult Index(int page = 1, int pageSize = 10)
        {
            pageSize = Math.Clamp(pageSize, 5, 50);
            var query = context.Products
                .AsNoTracking()
                .OrderByDescending(product => product.Id);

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
    }
}
