using Microsoft.EntityFrameworkCore;
using Mohandseto.Models;
using Mohandseto.Repository;

namespace Mohandseto.Repository.ProductUserRepository
{
    public class ProductUserReposirtory : EfLookupRepository<ProductUser>, IProductUserReposirtory
    {
        public ProductUserReposirtory(Context context) : base(context) { }

        protected override DbSet<ProductUser> Set => context.ProductUsers;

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
    }
}
