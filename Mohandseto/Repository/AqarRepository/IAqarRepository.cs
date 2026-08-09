using Mohandseto.Models;

namespace Mohandseto.Repository.AqarRepository
{
    public interface IAqarRepository
    {
        void Add(Aqar AqarNewData);
        void Delete(int Id);
        Aqar GetById(int AqarId);
        Aqar GetByIdIncludingDeleted(int AqarId);
        void HardDelete(int Id);
        void Restore(int Id);
        void Save();
        Task SaveAsync(CancellationToken cancellationToken = default);
        void Update(Aqar AqarData);
    }
}
