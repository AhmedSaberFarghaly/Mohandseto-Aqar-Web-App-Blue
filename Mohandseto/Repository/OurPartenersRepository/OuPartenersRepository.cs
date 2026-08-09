using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Mohandseto.Models;
using Mohandseto.Repository;

namespace Mohandseto.Repository.OurPartenersRepository
{
    public class OuPartenersRepository : EfSoftDeleteRepository<OurParteners>, IOuPartenersRepository
    {
        public OuPartenersRepository(Context context) : base(context) { }

        protected override DbSet<OurParteners> Set => context.Parteners;
        protected override Expression<Func<OurParteners, bool>> NotDeleted => partner => !partner.delete;
        protected override void MarkDeleted(OurParteners entity) => entity.delete = true;

        public OurParteners GetById(int Id)
        {
            return context.Parteners.Where(p => p.delete == false).FirstOrDefault(p => p.Id == Id);
        }
    }
}
