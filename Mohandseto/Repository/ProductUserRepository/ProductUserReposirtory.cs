using Microsoft.EntityFrameworkCore;
using Mohandseto.Models;

namespace Mohandseto.Repository.ProductUserRepository
{
    public class ProductUserReposirtory : IProductUserReposirtory
    {
        private readonly Context context;

        public ProductUserReposirtory(Context context)
        {
            this.context = context;
        }
        public List<ProductUser> GetAll()
        {
            return context.ProductUsers.AsNoTracking().ToList();
        }
        public ProductUser GetById(int Id)
        {
            return context.ProductUsers.FirstOrDefault(p => p.Id == Id);
        }
        public List<ProductUser> GetAllUserProducts(string UserId)
        {
            return context.ProductUsers.AsNoTracking().Where(P => P.UserId == UserId).ToList();
        }
        public List<ProductUser> GetAllProductOrders(int productID)
        {
            return context.ProductUsers.AsNoTracking().Where(p => p.ProductId == productID).ToList();
        }
        public List<ProductUser> GetAllProductOrdersInDate(DateTime OrdersTime)
        {
            return context.ProductUsers.AsNoTracking().Where(p => p.Time == OrdersTime).ToList();
        }
        public void Add(ProductUser orderData)
        {
            context.ProductUsers.Add(orderData);
        }
        public void Update(ProductUser orderUpdatedData)
        {
            context.ProductUsers.Update(orderUpdatedData);
        }
        public void Delete(int Id)
        {
            ProductUser orgOrder = context.ProductUsers.FirstOrDefault(o => o.Id == Id);
            context.ProductUsers.Remove(orgOrder);
        }
        public void Save()
        {
            context.SaveChanges();
        }
    }
}
