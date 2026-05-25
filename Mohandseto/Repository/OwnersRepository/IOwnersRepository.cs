using Mohandseto.Models;

namespace Mohandseto.Repository.OwnersRepository
{
    public interface IOwnersRepository
    {
        void Add(Owners owner);
        void Delete(int id);
        List<Owners> GetAll();
        Owners GetById(int Id);
        void Save();
        void Update(Owners owner);
    }
}