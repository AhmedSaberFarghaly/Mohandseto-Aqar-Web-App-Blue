using Mohandseto.Models;

namespace Mohandseto.Repository.AqarRepository
{
    public interface IAqarRepository
    {
        void Add(Aqar AqarNewData);
        void Delete(int Id);
        List<Aqar> GetAll();
        List<Aqar> GetAllDeletedAqar();
        List<Aqar> GetAllWithDeletedAqar();
        List<Aqar> GetAqartoHome();
        Aqar GetById(int AqarId);
        Aqar GetByIdIncludingDeleted(int AqarId);
        List<Aqar> GetByArea(int Area);
        List<Aqar> GetByPostDate(DateTime time);
        List<Aqar> GetByPrice(int price);
        List<Aqar> GetByRegion(string Region);
        //List<Aqar> GetByState(string State);
        void HardDelete(int Id);
        void Restore(int Id);
        void Save();
        void Update(Aqar AqarData);
    }
}