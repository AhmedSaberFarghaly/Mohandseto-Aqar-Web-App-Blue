using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Mohandseto.Models;

namespace Mohandseto.Repository
{
    /// <summary>
    /// OwnersRepository and OuPartenersRepository each hand-rolled the same soft-delete
    /// GetAll/Add/Update/Delete/Save — a `delete` bool flag flipped instead of a real row
    /// removal — against their own DbSet, with only the entity type differing. This is that
    /// shared implementation; a concrete repository names its DbSet, how to filter out
    /// deleted rows, and how to mark one deleted. GetById stays on the concrete repository:
    /// the two differ enough there (company-name fallbacks, related Aqars) that forcing it
    /// into the base isn't worth it.
    ///
    /// Delete now no-ops when the id isn't found, instead of the original pattern of looking
    /// the row up through the same not-deleted filter and dereferencing the result
    /// unconditionally — a NullReferenceException on an unknown id or a double-delete in
    /// both repositories being merged here.
    /// </summary>
    public abstract class EfSoftDeleteRepository<TEntity> where TEntity : class
    {
        protected readonly Context context;

        protected EfSoftDeleteRepository(Context context)
        {
            this.context = context;
        }

        protected abstract DbSet<TEntity> Set { get; }
        protected abstract Expression<Func<TEntity, bool>> NotDeleted { get; }
        protected abstract void MarkDeleted(TEntity entity);

        public List<TEntity> GetAll() => Set.AsNoTracking().Where(NotDeleted).ToList();

        public void Add(TEntity entity) => Set.Add(entity);

        public void Update(TEntity entity) => context.Update(entity);

        public void Delete(int id)
        {
            var existing = Set.Find(id);
            if (existing is null) return;
            MarkDeleted(existing);
            context.Update(existing);
        }

        public void Save() => context.SaveChanges();

        public Task SaveAsync(CancellationToken cancellationToken = default) =>
            context.SaveChangesAsync(cancellationToken);
    }
}
