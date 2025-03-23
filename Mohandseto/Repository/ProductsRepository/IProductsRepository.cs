using Mohandseto.Models;

namespace Mohandseto.Repository.ProductsRepository
{
    public interface IProductsRepository
    {
        void Add(Products Productdata);
        void Delete(int id);
        List<Products> GetAll();
        Products GetById(int id);
        Products GetByName(string Name);
        void Save();
        void Update(Products Productupdate);
    }
}