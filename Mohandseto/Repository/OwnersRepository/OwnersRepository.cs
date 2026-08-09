using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Mohandseto.Models;
using Mohandseto.Repository;

namespace Mohandseto.Repository.OwnersRepository
{
    public class OwnersRepository : EfSoftDeleteRepository<Owners>, IOwnersRepository
    {
        public OwnersRepository(Context context) : base(context) { }

        protected override DbSet<Owners> Set => context.owners;
        protected override Expression<Func<Owners, bool>> NotDeleted => owner => !owner.delete;
        protected override void MarkDeleted(Owners entity) => entity.delete = true;

        public Owners GetById(int Id)
        {
            return context.owners.Where(o => o.delete == false).FirstOrDefault(o => o.Id == Id);
        }
    }
}
