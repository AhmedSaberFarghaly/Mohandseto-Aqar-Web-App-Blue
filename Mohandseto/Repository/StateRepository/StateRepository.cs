using Microsoft.EntityFrameworkCore;
using Mohandseto.Models;
using Mohandseto.Repository;

namespace Mohandseto.Repository.StateRepository
{
    public class StateRepository : EfLookupRepository<States>, IStateRepository
    {
        public StateRepository(Context context) : base(context) { }

        protected override DbSet<States> Set => context.states;

        public List<Aqar> GetSolid()
        {
            return context.Aqars
                .AsNoTracking()
                .Where(a => a.state.Name == "تم البيع")
                .Select(a => new Aqar
                {
                    Id = a.Id,
                    EndDate = a.EndDate,
                    EndPrice = a.EndPrice,
                    Region = a.Region,
                    Price = a.Price,
                    state = a.state
                })
                .OrderByDescending(a => a.EndDate)
                .Take(8)
                .ToList();
        }

        // Dashboard home loads on every admin request; the sync version above still
        // backs a couple of rarely-hit call sites but this is the one on the hot path,
        // so it awaits the round trip instead of blocking a thread-pool thread for it.
        public async Task<List<Aqar>> GetSolidAsync()
        {
            return await context.Aqars
                .AsNoTracking()
                .Where(a => a.state.Name == "تم البيع")
                .Select(a => new Aqar
                {
                    Id = a.Id,
                    EndDate = a.EndDate,
                    EndPrice = a.EndPrice,
                    Region = a.Region,
                    Price = a.Price,
                    state = a.state
                })
                .OrderByDescending(a => a.EndDate)
                .Take(8)
                .ToListAsync();
        }

        public int GetAvailableCount()
        {
            return context.Aqars
                .AsNoTracking()
                .Count(a => !a.SoftDelete && a.state != null && a.state.Name == "متاح");
        }

        public int GetSoldCount()
        {
            return context.Aqars
                .AsNoTracking()
                .Count(a => a.state != null && a.state.Name == "تم البيع");
        }

        public int GetUnavailableCount()
        {
            return context.Aqars
                .AsNoTracking()
                .Count(a => !a.SoftDelete && a.state != null && a.state.Name == "غير متاح");
        }
    }
}
