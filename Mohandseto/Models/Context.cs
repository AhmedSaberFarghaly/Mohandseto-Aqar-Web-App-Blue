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
        public virtual DbSet<TypesOfAqar> TypesOfAqar { get; set; }
        public virtual DbSet<OfferType> OfferType { get; set; }
        public virtual DbSet<States> states { get; set; }
        public virtual DbSet<Owners> owners { get; set; }
        public virtual DbSet<OurParteners> Parteners { get; set; }
        public virtual DbSet<Marketing> Marketing { get; set; }
        public virtual DbSet<PurchaseRequest> PurchaseRequests { get; set; }
        public virtual DbSet<PurchaseRequestInterest> PurchaseRequestInterests { get; set; }
        public virtual DbSet<AdSlide> AdSlides { get; set; }
        public virtual DbSet<AqarTarget> AqarTargets { get; set; }
        public virtual DbSet<AqarRegion> AqarRegions { get; set; }
        public virtual DbSet<SadatMap> SadatMaps { get; set; }
        public virtual DbSet<FavoriteProperty> FavoriteProperties { get; set; }

        public virtual DbSet<FeedBack> FeedBacks { get; set; }
       



        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
            {
                optionsBuilder.UseSqlServer("Server=DESKTOP-388CMI0\\SQLEXPRESS;Database=MohandsetoAqarDB;Trusted_Connection=True;TrustServerCertificate=true;");
            }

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
            modelBuilder.Entity<ApplicationIdentityUser>(entity =>
            {
                entity.Property(u => u.UserName).HasMaxLength(50); // Set DB column size
            });

            modelBuilder.Entity<Aqar>()
                .HasIndex(a => new { a.SoftDelete, a.PostDate, a.Id });

            modelBuilder.Entity<Aqar>()
                .HasIndex(a => new { a.SoftDelete, a.OfferType, a.Type });

            modelBuilder.Entity<Aqar>()
                .HasIndex(a => new { a.SoftDelete, a.IsFeatured, a.TypeRank, a.TargetRank });

            modelBuilder.Entity<Aqar>()
                .HasIndex(a => new { a.SoftDelete, a.Area });

            modelBuilder.Entity<Aqar>()
                .HasIndex(a => new { a.SoftDelete, a.Region });

            modelBuilder.Entity<Aqar>()
                .HasIndex(a => new { a.SoftDelete, a.Target });

            modelBuilder.Entity<AqarUser>()
                .HasIndex(offer => new { offer.AqarId, offer.PriceOffer });

            modelBuilder.Entity<AqarUser>()
                .HasIndex(offer => new { offer.UserId, offer.Time });

            modelBuilder.Entity<Marketing>()
                .HasIndex(item => new { item.softDelete, item.Id });

            modelBuilder.Entity<PurchaseRequest>()
                .HasIndex(item => new { item.SoftDelete, item.IsVisible, item.CreatedAt });

            modelBuilder.Entity<PurchaseRequestInterest>()
                .HasIndex(item => new { item.PurchaseRequestId, item.UserId })
                .IsUnique();

            modelBuilder.Entity<PurchaseRequestInterest>()
                .HasOne(item => item.PurchaseRequest)
                .WithMany(item => item.Interests)
                .HasForeignKey(item => item.PurchaseRequestId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<AdSlide>()
                .HasIndex(item => new { item.SoftDelete, item.IsActive, item.DisplayOrder });

            modelBuilder.Entity<AqarTarget>()
                .HasIndex(item => new { item.SoftDelete, item.DisplayOrder });

            modelBuilder.Entity<AqarRegion>()
                .HasIndex(item => new { item.SoftDelete, item.DisplayOrder });

            modelBuilder.Entity<SadatMap>()
                .HasIndex(item => new { item.SoftDelete, item.IsActive, item.DisplayOrder });

            modelBuilder.Entity<FavoriteProperty>()
                .HasIndex(item => new { item.UserId, item.PropertyKey })
                .IsUnique();

            modelBuilder.Entity<FavoriteProperty>()
                .HasOne(item => item.User)
                .WithMany()
                .HasForeignKey(item => item.UserId)
                .OnDelete(DeleteBehavior.Cascade);

        }
        public DbSet<Mohandseto.ViewModel.RegisterViewModel> RegisterViewModel { get; set; } = default!;
        public DbSet<Mohandseto.ViewModel.ApplyOfferViewModel> ApplyOfferViewModel { get; set; } = default!;

    }
}
