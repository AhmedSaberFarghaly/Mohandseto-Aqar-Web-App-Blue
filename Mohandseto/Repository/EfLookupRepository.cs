using Microsoft.EntityFrameworkCore;
using Mohandseto.Models;

namespace Mohandseto.Repository
{
    /// <summary>
    /// TypesOfAqarRepository, OfferTypeRepository, and StateRepository each hand-rolled the
    /// same four members — GetAll/Add/Update/Delete/Save against a single-table, integer-Id
    /// lookup entity — with only the DbSet differing between them. This is that shared
    /// implementation; a concrete repository only has to say which DbSet it owns and add
    /// whatever entity-specific queries it needs on top.
    ///
    /// Delete no-ops when the id isn't found rather than passing null to DbSet.Remove — two
    /// of the three repositories this replaces used to throw in that case (their own copy of
    /// this method didn't null-check); folding them into one implementation also fixes that
    /// inconsistency instead of picking one of the two behaviors to keep.
    /// </summary>
    public abstract class EfLookupRepository<TEntity> where TEntity : class
    {
        protected readonly Context context;

        protected EfLookupRepository(Context context)
        {
            this.context = context;
        }

        protected abstract DbSet<TEntity> Set { get; }

        public List<TEntity> GetAll() => Set.AsNoTracking().ToList();

        public void Add(TEntity entity) => Set.Add(entity);

        public void Update(TEntity entity) => context.Update(entity);

        public void Delete(int id)
        {
            var existing = Set.Find(id);
            if (existing != null) Set.Remove(existing);
        }

        public void Save() => context.SaveChanges();

        // Added so already-async admin actions (AddType/UpdateType/DeleteType and their
        // OfferType/State counterparts) can await the save instead of blocking a
        // thread-pool thread on it — they already await a CRM publish call right after,
        // so the method was async either way.
        public Task SaveAsync(CancellationToken cancellationToken = default) =>
            context.SaveChangesAsync(cancellationToken);
    }
}
