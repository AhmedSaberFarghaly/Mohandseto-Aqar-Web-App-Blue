using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Mohandseto.Models;
using System.Linq;

namespace Mohandseto.Repository.TypesofAqarRepository
{
    public class TypesOfAqarRepository : ITypesOfAqarRepository
    {
        private readonly Context context;

        public TypesOfAqarRepository(Context context)
        {
            this.context = context;
        }
        public List<TypesOfAqar> GetAll()
        {

            return context.TypesOfAqar.AsNoTracking().ToList();
        }
        public void Add(TypesOfAqar TypeName)
        {
            context.TypesOfAqar.Add(TypeName);
        }
        public void Update(TypesOfAqar TypeName)
        {
            context.Update(TypeName);
        }
        public void Delete(int TypeId)
        {
            TypesOfAqar Orgtype = context.TypesOfAqar.FirstOrDefault(t => t.Id == TypeId);
            context.TypesOfAqar.Remove(Orgtype);
        }
        public void Save()
        {
            context.SaveChanges();
        }
    }
}
