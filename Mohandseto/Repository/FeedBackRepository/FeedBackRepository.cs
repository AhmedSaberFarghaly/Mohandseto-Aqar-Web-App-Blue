using Microsoft.EntityFrameworkCore;
using Mohandseto.Models;
using Mohandseto.Repository;

namespace Mohandseto.Repository.FeedBackRepository
{
    public class FeedBackRepository : EfLookupRepository<FeedBack>, IFeedBackRepository
    {
        public FeedBackRepository(Context context) : base(context) { }

        protected override DbSet<FeedBack> Set => context.FeedBacks;

        public FeedBack GetById(int Id)
        {
            return context.FeedBacks.FirstOrDefault(p => p.Id == Id);
        }
    }
}
