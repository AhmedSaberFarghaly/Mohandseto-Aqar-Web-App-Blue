using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Mohandseto.ViewModel;

namespace Mohandseto.Models
{
    public class Context:IdentityDbContext<ApplicationIdentityUser>
    {
        public Context(DbContextOptions<Context> options):base(options) { }
        
        public virtual DbSet<Aqar> Aqars { get; set; }
        public virtual DbSet<Products> Products { get; set; }
        public virtual DbSet<Categories> Categories { get; set; }
        public virtual DbSet<AqarUser> AqarUsers { get; set; }
        public virtual DbSet<ProductUser> ProductUsers { get; set; }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            optionsBuilder.UseSqlServer("Server=.;Database=MohandsetoAqarDB;Trusted_Connection=True;TrustServerCertificate=true;");
        }
        public DbSet<Mohandseto.ViewModel.RegisterViewModel> RegisterViewModel { get; set; } = default!;
        public DbSet<Mohandseto.ViewModel.ApplyOfferViewModel> ApplyOfferViewModel { get; set; } = default!;

    }
}
