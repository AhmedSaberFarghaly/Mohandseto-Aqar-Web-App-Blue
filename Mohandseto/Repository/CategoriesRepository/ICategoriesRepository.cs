using Mohandseto.Models;

namespace Mohandseto.Repository.CategoriesRepository
{
    public interface ICategoriesRepository
    {
        void Add(Categories CategoryData);
        void Delete(int id);
        List<Categories> GetAll();
        Categories GetById(int id);
        Categories GetByName(string CatName);
        void Save();
        void Update(Categories CategoryData);
    }
}