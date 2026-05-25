using Mohandseto.Models;

namespace Mohandseto.Repository.FeedBackRepository
{
    public interface IFeedBackRepository
    {
        void Add(FeedBack feedback);
        void Delete(int id);
        List<FeedBack> GetAll();
        FeedBack GetById(int Id);
        void Save();
    }
}