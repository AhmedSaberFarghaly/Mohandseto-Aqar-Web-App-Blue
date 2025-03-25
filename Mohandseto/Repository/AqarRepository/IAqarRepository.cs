using Mohandseto.Models;

namespace Mohandseto.Repository.AqarRepository
{
    public interface IAqarRepository
    {
        void Add(Aqar AqarNewData);
        void Delete(int Id);
        List<Aqar> GetAll();
        Aqar GetById(int AqarId);
        List<Aqar> GetByArea(int Area);
        List<Aqar> GetByPostDate(DateTime time);
        List<Aqar> GetByPrice(int price);
        List<Aqar> GetByRegion(string Region);
        List<Aqar> GetByState(string State);
        void Save();
        void Update(Aqar AqarData);
    }
}