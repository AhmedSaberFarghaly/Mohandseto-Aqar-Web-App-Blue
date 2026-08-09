using Microsoft.EntityFrameworkCore;
using Mohandseto.Models;
using Mohandseto.Repository;

namespace Mohandseto.Repository.ProductsRepository
{
    public class ProductsRepository : EfLookupRepository<Products>, IProductsRepository
    {
        public ProductsRepository(Context context) : base(context) { }

        protected override DbSet<Products> Set => context.Products;

        public Products GetById(int id)
        {
            return context.Products.FirstOrDefault(p => p.Id == id);
        }

        public Products GetByName(string Name)
        {
            return context.Products.FirstOrDefault(p => p.Name == Name);
        }
    }
}
