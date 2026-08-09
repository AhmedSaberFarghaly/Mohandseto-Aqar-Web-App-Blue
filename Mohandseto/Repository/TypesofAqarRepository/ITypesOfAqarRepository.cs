using Mohandseto.Models;

namespace Mohandseto.Repository.TypesofAqarRepository
{
    public interface ITypesOfAqarRepository
    {
        void Add(TypesOfAqar TypeName);
        void Delete(int TypeId);
        List<TypesOfAqar> GetAll();
        void Save();
        Task SaveAsync(CancellationToken cancellationToken = default);
        void Update(TypesOfAqar TypeName);
    }
}