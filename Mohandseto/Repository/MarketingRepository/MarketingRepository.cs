using Microsoft.EntityFrameworkCore;
using Mohandseto.Models;

namespace Mohandseto.Repository.MarketingRepository
{
    public class MarketingRepository : IMarketingRepository
    {
        private readonly Context context;

        public MarketingRepository(Context context)
        {
            this.context = context;
        }

        public List<Marketing> GetAll()
        {
            return context.Marketing.AsNoTracking().ToList();
        }
        public Marketing GetById(int Id)
        {
            return context.Marketing.FirstOrDefault(m => m.Id == Id);
        }
        public void Add(Marketing marketing)
        {
            context.Marketing.Add(marketing);
        }

        public void Update(Marketing marketing)
        {
            context.Marketing.Update(marketing);
        }
        public void Delete(int Id)
        {
            Marketing marketing = context.Marketing.FirstOrDefault(GetById(Id));
            if (marketing != null)
            {
                context.Marketing.Remove(marketing);
            }
        }
        public void SoftDelete(int Id)
        {
            Marketing orgData = context.Marketing.FirstOrDefault(m => m.Id == Id);
            if (orgData != null)
            {
                context.Marketing
                    .Where(m => m.Id == Id)
                    .ExecuteUpdate(setters => setters.SetProperty(m => m.softDelete,true));
            }
        }
        public void save()
        {
            context.SaveChanges();
        }
    }
}
