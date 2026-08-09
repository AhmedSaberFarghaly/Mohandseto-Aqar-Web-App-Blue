using Mohandseto.Models;

namespace Mohandseto.Repository.OurPartenersRepository
{
    public interface IOuPartenersRepository
    {
        void Add(OurParteners OurPartener);
        void Delete(int id);
        List<OurParteners> GetAll();
        OurParteners GetById(int Id);
        void Save();
        Task SaveAsync(CancellationToken cancellationToken = default);
        void Update(OurParteners OurPartener);
    }
}