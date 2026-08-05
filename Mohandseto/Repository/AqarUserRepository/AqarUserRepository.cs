using Microsoft.EntityFrameworkCore;
using Mohandseto.Models;

namespace Mohandseto.Repository.AqarUserRepository
{
    public class AqarUserRepository : IAqarUserRepository
    {
        private readonly Context context;

        public AqarUserRepository(Context context)
        {
            this.context = context;
        }
        public List<AqarUser> GetAll()
        {
            return context.AqarUsers.AsNoTracking().ToList();
        }
        public List<AqarUser> GetAllUserOffers(string UserId)
        {
            return context.AqarUsers.AsNoTracking().Where(A => A.UserId == UserId).ToList();
        }
        public List<AqarUser> GetAllAqarOffers(int AqarId)
        {
            return context.AqarUsers.AsNoTracking().Where(A => A.AqarId == AqarId).ToList();
        }
        public List<AqarUser> GetTopOffers(int AqarId)
        {
            var top5 = context.AqarUsers.AsNoTracking().Where(Q=>Q.AqarId== AqarId).OrderByDescending(A => A.PriceOffer).Take(5).ToList();
            return top5;
        }
        public void Update(AqarUser AqarUserData)
        {
            context.Update(AqarUserData);
        }
        public AqarUser ReturnOldOffer(string UserId, int AqarId)
        {
            var oldoffer = context.AqarUsers.FirstOrDefault(a => a.AqarId == AqarId && a.UserId == UserId);
            return oldoffer;
        }
        public void Add(AqarUser AqarOffer)
        {
            context.AqarUsers.Add(AqarOffer);
        }
        public void Delete(int id)
        {
            AqarUser orgData = context.AqarUsers.FirstOrDefault(A => A.Id == id);
            context.AqarUsers.Remove(orgData);
        }
        public void Save()
        {
            context.SaveChanges();
        }
    }
}
