using System.Net;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.EntityFrameworkCore;
using Microsoft.Net.Http.Headers;
using Mohandseto.Models;
using Mohandseto.Repository.AqarRepository;
using Mohandseto.Repository.AqarUserRepository;
using Mohandseto.Repository.CategoriesRepository;
using Mohandseto.Repository.EmailServiceRepository;
using Mohandseto.Repository.FeedBackRepository;
using Mohandseto.Repository.MarketingRepository;
using Mohandseto.Repository.OffertypeRepository;
using Mohandseto.Repository.OurPartenersRepository;
using Mohandseto.Repository.OwnersRepository;
using Mohandseto.Repository.ProductsRepository;
using Mohandseto.Repository.ProductUserRepository;
using Mohandseto.Repository.StateRepository;
using Mohandseto.Repository.TypesofAqarRepository;



namespace Mohandseto
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);
            // Add services to the container.
            builder.Services.AddResponseCompression(options =>
            {
                options.EnableForHttps = true;
                options.Providers.Add<BrotliCompressionProvider>();
                options.Providers.Add<GzipCompressionProvider>();
            });
            builder.Services.AddRateLimiter(options =>
            {
                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
                options.AddFixedWindowLimiter("forms", limiterOptions =>
                {
                    limiterOptions.PermitLimit = 20;
                    limiterOptions.Window = TimeSpan.FromMinutes(1);
                    limiterOptions.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
                    limiterOptions.QueueLimit = 5;
                });
            });
            builder.Services.AddControllersWithViews().AddNewtonsoftJson(x => x.SerializerSettings.ReferenceLoopHandling =
                            Newtonsoft.Json.ReferenceLoopHandling.Ignore);
            builder.Services.AddMemoryCache();
            var connectionString = builder.Configuration.GetConnectionString("Conn")
                ?? builder.Configuration["ConnectionString:Conn"];

            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException("Database connection string 'Conn' is not configured.");
            }

            builder.Services.AddDbContext<Context>(options =>
                            options.UseSqlServer(connectionString));
            // Configure Identity Options
            builder.Services.Configure<IdentityOptions>(options =>
            {
                // Allow only alphabetic characters and space in usernames
                options.User.AllowedUserNameCharacters =
                    "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ ";

                // Optional: Disable alphanumeric-only restriction
                options.User.RequireUniqueEmail = true;
            });
            builder.Services.AddScoped<IAqarRepository,AqarRepository>();
            builder.Services.AddScoped<ICategoriesRepository,CategoriesRepository>();
            builder.Services.AddScoped<IProductsRepository,ProductsRepository>();
            builder.Services.AddScoped<IAqarUserRepository,AqarUserRepository>();
            builder.Services.AddScoped<IProductUserReposirtory,ProductUserReposirtory>();
            builder.Services.AddScoped<ITypesOfAqarRepository, TypesOfAqarRepository>();
            builder.Services.AddScoped<IOfferTypeRepository, OfferTypeRepository>();
            builder.Services.AddScoped<IStateRepository, StateRepository>();
            builder.Services.AddScoped<IOwnersRepository, OwnersRepository>();
            builder.Services.AddScoped<IOuPartenersRepository, OuPartenersRepository>();
            builder.Services.AddScoped<IFeedBackRepository, FeedBackRepository>();
            builder.Services.AddScoped<IMarketingRepository, MarketingRepository>();
            builder.Services.AddIdentity<ApplicationIdentityUser, IdentityRole>(options=>
            {
                options.Tokens.PasswordResetTokenProvider = TokenOptions.DefaultProvider;
                options.Tokens.EmailConfirmationTokenProvider = TokenOptions.DefaultEmailProvider;
                options.Password.RequireDigit = false;          // Not required to include a digit
                options.Password.RequireLowercase = false;      // Not required to include lowercase
                options.Password.RequireUppercase = false;      // Not required to include uppercase
                options.Password.RequireNonAlphanumeric = false; // Not required to include special characters
                options.Password.RequiredLength = 6;

            })
             .AddEntityFrameworkStores<Context>()
             .AddDefaultTokenProviders();

            builder.Services.Configure<IdentityOptions>(options =>
            {
                options.SignIn.RequireConfirmedPhoneNumber = false;
            });
            builder.Services.ConfigureApplicationCookie(options =>
            {
                options.Cookie.HttpOnly = true;
                options.Cookie.SameSite = Microsoft.AspNetCore.Http.SameSiteMode.Lax;
                options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
                options.SlidingExpiration = true;
                options.ExpireTimeSpan = TimeSpan.FromHours(8);
            });
            builder.Services.AddHttpClient();
            builder.Services.AddScoped<WhatsAppService>();
            builder.WebHost.ConfigureKestrel(options =>
                options.Limits.MaxRequestBodySize = 520 * 1024 * 1024
            );
            builder.Services.Configure<FormOptions>(options =>
            options.MultipartBodyLengthLimit = 520 * 1024 * 1024
            );
            builder.Services.Configure<EmailSettings>(builder.Configuration.GetSection("EmailSettings"));
            builder.Services.AddTransient<IEmailServiceRepository, EmailServiceRepository>();
            builder.Services.Configure<DataProtectionTokenProviderOptions>(opt =>
                     opt.TokenLifespan = TimeSpan.FromHours(24));
            

            var app = builder.Build();

            // Configure the HTTP request pipeline.
            app.UseExceptionHandler("/Home/Error");
            app.UseStatusCodePagesWithReExecute("/Home/Error", "?statusCode={0}");
            if (!app.Environment.IsDevelopment())
            {
                app.UseHsts();
            }
            //app.UseExceptionHandler(c => c.Run(async context =>
            //{
            //    var exceptionHandlerFeature = context.Features.Get<IExceptionHandlerFeature>();
            //    if (exceptionHandlerFeature is not null)
            //    {
            //        var logger = app.Services.GetRequiredService<ILogger<Program>>();
            //        logger.LogError(exceptionHandlerFeature.Error, "Unhandled Exception");

            //        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            //        context.Response.ContentType = "text/html";

            //        await context.Response.WriteAsync("<html><body>\r\n" +
            //                                         "<div style='padding: 20px; font-family: Arial; text-align:center'>\r\n" +
            //                                         "<h2>Something went wrong</h2>\r\n" +
            //                                         "<p>We're sorry for the inconvenience.</p>\r\n" +
            //                                         "</div></body></html>");
            //    }
            //}));
            app.UseHttpsRedirection();
            app.UseResponseCompression();
            app.Use(async (context, next) =>
            {
                context.Response.Headers["X-Content-Type-Options"] = "nosniff";
                context.Response.Headers["X-Frame-Options"] = "SAMEORIGIN";
                context.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
                context.Response.Headers["X-XSS-Protection"] = "0";
                await next();
            });

            var aqarImageFallbackPath = Path.Combine(app.Environment.WebRootPath, "Templete", "img", "property-1.jpg");
            app.Use(async (context, next) =>
            {
                var requestPath = context.Request.Path.Value ?? string.Empty;
                if (requestPath.StartsWith("/photos/AqarImages/", StringComparison.OrdinalIgnoreCase))
                {
                    var relativePath = requestPath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
                    var physicalPath = Path.Combine(app.Environment.WebRootPath, relativePath);

                    if (!File.Exists(physicalPath) && File.Exists(aqarImageFallbackPath))
                    {
                        context.Response.StatusCode = StatusCodes.Status200OK;
                        context.Response.ContentType = "image/jpeg";
                        context.Response.Headers[HeaderNames.CacheControl] = "public,max-age=86400";
                        await context.Response.SendFileAsync(aqarImageFallbackPath);
                        return;
                    }
                }

                await next();
            });

            app.UseStaticFiles(new StaticFileOptions
            {
                OnPrepareResponse = ctx =>
                {
                    const int durationInSeconds = 60 * 60 * 24 * 30;
                    ctx.Context.Response.Headers[HeaderNames.CacheControl] =
                        $"public,max-age={durationInSeconds}";
                }
            });

            app.UseRouting();

            app.UseRateLimiter();
            app.UseAuthentication();
            app.UseAuthorization();

            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}");
            app.Run();
        }
    }
}
