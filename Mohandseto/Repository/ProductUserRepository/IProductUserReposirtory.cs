using Mohandseto.Models;

namespace Mohandseto.Repository.ProductUserRepository
{
    public interface IProductUserReposirtory
    {
        void Add(ProductUser orderData);
        void Delete(int Id);
        List<ProductUser> GetAll();
        List<ProductUser> GetAllProductOrders(int productID);
        List<ProductUser> GetAllProductOrdersInDate(DateTime OrdersTime);
        List<ProductUser> GetAllUserProducts(string UserId);
        ProductUser GetById(int Id);
        void Save();
        void Update(ProductUser orderUpdatedData);
    }
}