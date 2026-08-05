using Microsoft.EntityFrameworkCore;
using Mohandseto.Models;

namespace Mohandseto.Repository.ProductsRepository
{
    public class ProductsRepository : IProductsRepository
    {
        private readonly Context context;

        public ProductsRepository(Context context)
        {
            this.context = context;
        }
        public List<Products> GetAll()
        {
            return context.Products.AsNoTracking().ToList();
        }
        public Products GetById(int id)
        {
            return context.Products.FirstOrDefault(p => p.Id == id);
        }
        public Products GetByName(string Name)
        {
            return context.Products.FirstOrDefault(p => p.Name == Name);
        }
        public void Add(Products Productdata)
        {
            context.Products.Add(Productdata);
        }
        public void Update(Products Productupdate)
        {
            context.Products.Update(Productupdate);
        }
        public void Delete(int id)
        {
            Products orgProduct = GetById(id);
            context.Products.Remove(orgProduct);
        }
        public void Save()
        {
            context.SaveChanges();
        }
    }
}
