using Mohandseto.Models;

namespace Mohandseto.Repository.AqarUserRepository
{
    public interface IAqarUserRepository
    {
        void Add(AqarUser AqarOffer);
        void Delete(int id);
        List<AqarUser> GetAll();
        List<AqarUser> GetAllAqarOffers(int AqarId);
        List<AqarUser> GetAllUserOffers(string UserId);
        List<AqarUser> GetTopOffers(int AqarId);
        void Save();
        void Update(AqarUser AqarUserData);
        AqarUser ReturnOldOffer(string UserId, int AqarId);
    }
}