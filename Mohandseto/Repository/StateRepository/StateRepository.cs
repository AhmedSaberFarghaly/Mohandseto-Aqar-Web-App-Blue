using Microsoft.EntityFrameworkCore;
using Mohandseto.Models;
using Mohandseto.Repository.AqarRepository;

namespace Mohandseto.Repository.StateRepository
{
    public class StateRepository : IStateRepository
    {
        private readonly Context context;
        private readonly IAqarRepository aqar;

        public StateRepository(Context context,
                                IAqarRepository aqar)
        {
            this.context = context;
            this.aqar = aqar;
        }

        public List<States> GetAll()
        {
            return context.states
                .AsNoTracking()
                .ToList();
        }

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

        public void Add(States StateName)
        {
            context.states.Add(StateName);
        }

        public void Update(States StateName)
        {
            context.Update(StateName);
        }

        public void Delete(int StateId)
        {
            States OrgState = context.states.FirstOrDefault(s => s.Id == StateId);
            if (OrgState != null)
            {
                context.states.Remove(OrgState);
            }
        }

        public void Save()
        {
            context.SaveChanges();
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
