using Microsoft.EntityFrameworkCore;
using Mohandseto.Models;

namespace Mohandseto.Repository.OwnersRepository
{
    public class OwnersRepository:IOwnersRepository
    {
        private readonly Context context;

        public OwnersRepository(Context context)
        {
            this.context = context;
        }

        public List<Owners> GetAll()
        {
            return context.owners.AsNoTracking().Where(o => o.delete == false).ToList();
        }
        public Owners GetById(int Id)
        {
            return context.owners.Where(o => o.delete == false).FirstOrDefault(o => o.Id == Id);
        }

        public void Add(Owners owner)
        {
            context.Add(owner);
        }
        public void Update(Owners owner)
        {
            context.Update(owner);
        }

        public void Delete(int id)
        {
            Owners orgOwner = GetById(id);
            orgOwner.delete = true;

            context.Update(orgOwner);
        }
        public void Save()
        {
            context.SaveChanges();
        }
    }
}
