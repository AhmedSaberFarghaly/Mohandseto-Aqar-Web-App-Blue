using Microsoft.EntityFrameworkCore;
using Mohandseto.Models;
using Mohandseto.Repository;

namespace Mohandseto.Repository.CategoriesRepository
{
    public class CategoriesRepository : EfLookupRepository<Categories>, ICategoriesRepository
    {
        public CategoriesRepository(Context context) : base(context) { }

        protected override DbSet<Categories> Set => context.Categories;

        public Categories GetByName(string CatName)
        {
            return context.Categories.FirstOrDefault(c => c.Name == CatName);
        }

        public Categories GetById(int id)
        {
            return context.Categories.FirstOrDefault(c => c.Id == id);
        }
    }
}
