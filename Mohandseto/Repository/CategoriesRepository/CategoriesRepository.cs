using Microsoft.EntityFrameworkCore;
using Mohandseto.Models;

namespace Mohandseto.Repository.CategoriesRepository
{
    public class CategoriesRepository : ICategoriesRepository
    {
        private readonly Context context;

        public CategoriesRepository(Context context)
        {
            this.context = context;
        }
        public List<Categories> GetAll()
        {
            return context.Categories.AsNoTracking().ToList();
        }
        public Categories GetByName(string CatName)
        {
            return context.Categories.FirstOrDefault(c => c.Name == CatName);
        }
        public Categories GetById(int id)
        {
            return context.Categories.FirstOrDefault(c => c.Id == id);
        }

        public void Add(Categories CategoryData)
        {
            context.Categories.Add(CategoryData);
        }
        public void Update(Categories CategoryData)
        {
            context.Categories.Update(CategoryData);
        }
        public void Delete(int id)
        {
            Categories orgCategory = GetById(id);
            context.Categories.Remove(orgCategory);
        }
        public void Save()
        {
            context.SaveChanges();
        }
    }
}
