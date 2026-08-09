using Microsoft.EntityFrameworkCore;
using Mohandseto.Models;
using Mohandseto.Repository;

namespace Mohandseto.Repository.TypesofAqarRepository
{
    public class TypesOfAqarRepository : EfLookupRepository<TypesOfAqar>, ITypesOfAqarRepository
    {
        public TypesOfAqarRepository(Context context) : base(context) { }

        protected override DbSet<TypesOfAqar> Set => context.TypesOfAqar;
    }
}
