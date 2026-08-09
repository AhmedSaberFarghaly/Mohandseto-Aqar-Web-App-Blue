using Microsoft.EntityFrameworkCore;
using Mohandseto.Models;
using Mohandseto.Repository;

namespace Mohandseto.Repository.OffertypeRepository
{
    public class OfferTypeRepository : EfLookupRepository<OfferType>, IOfferTypeRepository
    {
        public OfferTypeRepository(Context context) : base(context) { }

        protected override DbSet<OfferType> Set => context.OfferType;
    }
}
