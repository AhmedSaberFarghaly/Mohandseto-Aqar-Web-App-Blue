using Mohandseto.Models;

namespace Mohandseto.Repository.MarketingRepository
{
    public interface IMarketingRepository
    {
        void Add(Marketing marketing);
        void Delete(int Id);
        List<Marketing> GetAll();
        Marketing GetById(int Id);
        void Update(Marketing marketing);
        void SoftDelete(int Id);
        void save();
    }
}