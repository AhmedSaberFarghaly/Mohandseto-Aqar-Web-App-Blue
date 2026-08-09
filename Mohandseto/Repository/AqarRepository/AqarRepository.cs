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

        public Task SaveAsync(CancellationToken cancellationToken = default)
        {
            return context.SaveChangesAsync(cancellationToken);
        }
    }
}
