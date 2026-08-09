using Microsoft.EntityFrameworkCore;
using Mohandseto.Models;
using Mohandseto.Repository;

namespace Mohandseto.Repository.AqarUserRepository
{
    public class AqarUserRepository : EfLookupRepository<AqarUser>, IAqarUserRepository
    {
        public AqarUserRepository(Context context) : base(context) { }

        protected override DbSet<AqarUser> Set => context.AqarUsers;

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
            return context.AqarUsers.AsNoTracking().Where(Q => Q.AqarId == AqarId).OrderByDescending(A => A.PriceOffer).Take(5).ToList();
        }

        public AqarUser ReturnOldOffer(string UserId, int AqarId)
        {
            return context.AqarUsers.FirstOrDefault(a => a.AqarId == AqarId && a.UserId == UserId);
        }
    }
}
