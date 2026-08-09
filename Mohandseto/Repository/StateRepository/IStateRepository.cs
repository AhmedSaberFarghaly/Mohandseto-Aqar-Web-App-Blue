using Mohandseto.Models;

namespace Mohandseto.Repository.StateRepository
{
    public interface IStateRepository
    {
        void Add(States StateName);
        void Delete(int StateId);
        List<States> GetAll();
        List<Aqar> GetSolid();
        Task<List<Aqar>> GetSolidAsync();
        void Save();
        Task SaveAsync(CancellationToken cancellationToken = default);
        void Update(States StateName);
         int GetUnavailableCount();
        int GetSoldCount();
        int GetAvailableCount();
    }
}