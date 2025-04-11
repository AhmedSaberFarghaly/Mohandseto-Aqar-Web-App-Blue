using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Mohandseto.ViewModel;
using System.Reflection.Emit;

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
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder); // This is crucial for Identity

            // Configure your additional entities here if needed
            modelBuilder.Entity<AqarUser>()
                .HasKey(au => au.Id); // Assuming AqarUser has an Id property

            // If you need to customize Identity tables
            modelBuilder.Entity<ApplicationIdentityUser>(entity =>
            {
                entity.Property(e => e.FrontND).HasColumnName("FrontND");
                entity.Property(e => e.BackND).HasColumnName("BackND");
                // Other customizations...
            });
        }
        public DbSet<Mohandseto.ViewModel.RegisterViewModel> RegisterViewModel { get; set; } = default!;
        public DbSet<Mohandseto.ViewModel.ApplyOfferViewModel> ApplyOfferViewModel { get; set; } = default!;

    }
}
