using Microsoft.EntityFrameworkCore;
using Mohandseto.Models;

namespace Mohandseto.Repository.OurPartenersRepository
{
    public class OuPartenersRepository:IOuPartenersRepository
    {
        private readonly Context context;

        public OuPartenersRepository(Context context)
        {
            this.context = context;
        }

        public List<OurParteners> GetAll()
        {
            return context.Parteners.AsNoTracking().Where(p => p.delete == false).ToList();
        }
        public OurParteners GetById(int Id)
        {
            return context.Parteners.Where(p => p.delete == false).FirstOrDefault(p => p.Id == Id);
        }

        public void Add(OurParteners OurPartener)
        {
            context.Add(OurPartener);
        }
        public void Update(OurParteners OurPartener)
        {
            context.Update(OurPartener);
        }

        public void Delete(int id)
        {
            OurParteners orgOwner = GetById(id);
            orgOwner.delete = true;

            context.Update(orgOwner);
        }
        public void Save()
        {
            context.SaveChanges();
        }
    }
}
