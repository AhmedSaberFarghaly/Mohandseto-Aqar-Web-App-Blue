using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Mohandseto.Models;
using Mohandseto.Repository.AqarRepository;
using Mohandseto.Repository.AqarUserRepository;
using Mohandseto.Repository.CategoriesRepository;
using Mohandseto.Repository.EmailServiceRepository;
using Mohandseto.Repository.ProductsRepository;
using Mohandseto.Repository.ProductUserRepository;

namespace Mohandseto
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);
            // Add services to the container.
            builder.Services.AddControllersWithViews();
            builder.Services.AddDbContext<Context>(options =>
                            options.UseSqlServer(builder.Configuration.GetConnectionString("Conn")));
            builder.Services.AddScoped<IAqarRepository,AqarRepository>();
            builder.Services.AddScoped<ICategoriesRepository,CategoriesRepository>();
            builder.Services.AddScoped<IProductsRepository,ProductsRepository>();
            builder.Services.AddScoped<IAqarUserRepository,AqarUserRepository>();
            builder.Services.AddScoped<IProductUserReposirtory,ProductUserReposirtory>();
            builder.Services.AddIdentity<ApplicationIdentityUser, IdentityRole>()
                            .AddEntityFrameworkStores<Context>()
                            .AddDefaultTokenProviders();
            builder.Services.Configure<EmailSettings>(builder.Configuration.GetSection("EmailSettings"));
            builder.Services.AddTransient<IEmailServiceRepository, EmailServiceRepository>();
            var app = builder.Build();

            // Configure the HTTP request pipeline.
            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Home/Error");
            }
            app.UseStaticFiles();

            app.UseRouting();

            app.UseAuthorization();

            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}");
            app.Run();
        }
    }
}
