using Microsoft.EntityFrameworkCore;
using Mohandseto.Models;

namespace Mohandseto.Repository.AqarRepository
{
    public class AqarRepository : IAqarRepository
    {
        private readonly Context context;

        public AqarRepository(Context context)
        {
            this.context = context;
        }
        public List<Aqar> GetAll()
        {
            return context.Aqars.ToList();
        }
        public Aqar GetById(int AqarId)
        {
            return context.Aqars.FirstOrDefault(A => A.Id == AqarId);
        }
        public List<Aqar> GetByArea(int Area)
        {
            return context.Aqars.Where(A => A.Area == Area).ToList();
        }
        public List<Aqar> GetByRegion(string Region)
        {
            return context.Aqars.Where(A => A.Region == Region).ToList();
        }
        public List<Aqar> GetByState(string State)
        {
            return context.Aqars.Where(A => A.State == State).ToList();
        }
        public List<Aqar> GetByPostDate(DateTime time)
        {
            return context.Aqars.Where(A => A.PostDate == time).ToList();
        }
        public List<Aqar> GetByPrice(int price)
        {
            return context.Aqars.Where(A => A.Price <= price).ToList();
        }
        public void Add(Aqar AqarNewData)
        {
            context.Aqars.Add(AqarNewData);
        }
        public void Update(Aqar AqarData)
        {
            context.Update(AqarData);
        }
        public void Delete(int Id)
        {
            Aqar orgAqar = context.Aqars.FirstOrDefault(a => a.Id == Id);
            context.Remove(orgAqar);
        }
        public void Save()
        {
            context.SaveChanges();
        }
    }
}
