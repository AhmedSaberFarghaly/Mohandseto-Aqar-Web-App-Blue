using Microsoft.EntityFrameworkCore;
using Mohandseto.Models;

namespace Mohandseto.Repository.OffertypeRepository
{
    public class OfferTypeRepository : IOfferTypeRepository
    {
        private readonly Context context;

        public OfferTypeRepository(Context context)
        {
            this.context = context;
        }
        public List<OfferType> GetAll()
        {

            return context.OfferType.AsNoTracking().ToList();
        }
        public void Add(OfferType OfferTypeeName)
        {
            context.OfferType.Add(OfferTypeeName);
        }
        public void Update(OfferType OfferTypeeName)
        {
            context.Update(OfferTypeeName);
        }
        public void Delete(int offertypeId)
        {
            OfferType OrgoferType = context.OfferType.FirstOrDefault(o => o.Id == offertypeId);
            context.OfferType.Remove(OrgoferType);
        }
        public void Save()
        {
            context.SaveChanges();
        }
    }
}
