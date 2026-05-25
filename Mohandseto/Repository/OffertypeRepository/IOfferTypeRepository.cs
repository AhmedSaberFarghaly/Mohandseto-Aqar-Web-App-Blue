using Mohandseto.Models;

namespace Mohandseto.Repository.OffertypeRepository
{
    public interface IOfferTypeRepository
    {
        void Add(OfferType OfferTypeeName);
        void Delete(int offertypeId);
        List<OfferType> GetAll();
        void Save();
        void Update(OfferType OfferTypeeName);
    }
}