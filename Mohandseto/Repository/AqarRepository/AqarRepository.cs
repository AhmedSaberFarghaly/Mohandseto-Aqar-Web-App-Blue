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
            return context.Aqars.
                            AsNoTracking().
                            Include(A => A.state).
                            Include(A => A.offerType).
                            Include(A => A.TypesOfAqar).
                            Where(A => A.SoftDelete == false).
                            ToList();

        }
        public List<Aqar> GetAllWithDeletedAqar()
        {
            return context.Aqars.
                            AsNoTracking().
                            Include(A => A.state).
                            Include(A => A.offerType).
                            Include(A => A.TypesOfAqar).
                            ToList();

        }
        public List<Aqar> GetAllDeletedAqar()
        {
            return context.Aqars.
                            AsNoTracking().
                            Include(A => A.state).
                            Include(A => A.offerType).
                            Include(A => A.TypesOfAqar).
                            Where(A => A.SoftDelete == true).
                            ToList();

        }
        public List<Aqar> GetAqartoHome()
        {
            return context.Aqars.
                            AsNoTracking().
                            Include(A => A.state).
                            Include(A => A.offerType).
                            Include(A => A.TypesOfAqar).
                            Where(A => A.SoftDelete == false).
                            Take(5).
                            ToList();
        }


        public Aqar GetById(int AqarId)
        {
            return context.Aqars.
                            Include(A => A.state).
                            Include(A => A.offerType).
                            Include(A => A.TypesOfAqar).
                            Where(A => A.SoftDelete == false).
                            FirstOrDefault(A => A.Id == AqarId);
        }
        public Aqar GetByIdIncludingDeleted(int AqarId)
        {
            return context.Aqars.
                            Include(A => A.state).
                            Include(A => A.offerType).
                            Include(A => A.TypesOfAqar).
                            FirstOrDefault(A => A.Id == AqarId);
        }
        public List<Aqar> GetByArea(int Area)
        {
            return context.Aqars.AsNoTracking().Where(A => A.Area == Area && A.SoftDelete == false).ToList();
        }
        public List<Aqar> GetByRegion(string Region)
        {
            return context.Aqars.AsNoTracking().Where(A => A.Region == Region && A.SoftDelete == false).ToList();
        }
        public void GetByState(string State)
        {
            //return context.Aqars.Where(A => A.State == State).ToList();
           
        }
        public List<Aqar> GetByPostDate(DateTime time)
        {
            return context.Aqars.AsNoTracking().Where(A => A.PostDate == time && A.SoftDelete == false).ToList();
        }
        public List<Aqar> GetByPrice(int price)
        {
            return context.Aqars.AsNoTracking().Where(A => A.Price <= price && A.SoftDelete == false).ToList();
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
            if (orgAqar != null)
            {
                orgAqar.SoftDelete = true;

                context.Update(orgAqar);
            }
        }
        public void HardDelete(int Id)
        {
            Aqar orgAqar = context.Aqars.FirstOrDefault(a => a.Id == Id);
            if (orgAqar != null)
            {
               context.Remove(orgAqar);
            }
        }
        public void Restore(int Id)
        {
            Aqar orgAqar = context.Aqars.FirstOrDefault(a => a.Id == Id);
            if (orgAqar != null)
            {
                orgAqar.SoftDelete = false;

                context.Update(orgAqar);
            }
        }
        public void Save()
        {
            context.SaveChanges();
        }
    }
}
