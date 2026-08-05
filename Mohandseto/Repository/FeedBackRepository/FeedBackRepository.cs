
using Microsoft.EntityFrameworkCore;
using Mohandseto.Models;

namespace Mohandseto.Repository.FeedBackRepository
{
    public class FeedBackRepository :IFeedBackRepository
    {
        private readonly Context context;

        public FeedBackRepository(Context context)
        {
            this.context = context;
        }
        public List<FeedBack> GetAll()
        {
            return context.FeedBacks.AsNoTracking().ToList();
        }
        public FeedBack GetById(int Id)
        {
            return context.FeedBacks.FirstOrDefault(p => p.Id == Id);
        }

        public void Add(FeedBack feedback)
        {
            context.Add(feedback);
        }

        public void Delete(int id)
        {
            FeedBack feedbackdata = GetById(id);


            context.Remove(feedbackdata);
        }
        public void Save()
        {
            context.SaveChanges();
        }
    }
}
