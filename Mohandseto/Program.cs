using System.Net;
using System.Threading.RateLimiting;
using System.IO.Compression;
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
                options.MimeTypes = ResponseCompressionDefaults.MimeTypes.Concat(new[]
                {
                    "application/json",
                    "application/javascript",
                    "image/svg+xml"
                });
            });
            builder.Services.Configure<BrotliCompressionProviderOptions>(options =>
                options.Level = CompressionLevel.Fastest);
            builder.Services.Configure<GzipCompressionProviderOptions>(options =>
                options.Level = CompressionLevel.Fastest);
            builder.Services.AddRateLimiter(options =>
            {
                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
                // AddFixedWindowLimiter (used previously) creates ONE bucket shared by every
                // request site-wide, from every visitor combined — not 20 requests per minute
                // per person, but 20 total for the whole site. Measured: a burst of 30
                // concurrent requests to a single public page left 5 of them stuck until the
                // window reset, indistinguishable from an outage. Partitioning by client IP
                // keeps the same limit per visitor while no longer letting one visitor's
                // traffic exhaust everyone else's budget — this is a fix, not a loosening.
                options.AddPolicy("forms", httpContext => RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 20,
                        Window = TimeSpan.FromMinutes(1),
                        QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                        QueueLimit = 5
                    }));
            });
            builder.Services.AddControllersWithViews(options =>
            {
                // Runs on every action so a suspension or permission change made in the CRM
                // reaches sessions that are already open, instead of waiting for the cookie
                // to expire. It no-ops for anonymous visitors and website-only accounts.
                options.Filters.Add<Mohandseto.Services.SharedAccountGuardFilter>();
            }).AddNewtonsoftJson(x => x.SerializerSettings.ReferenceLoopHandling =
                            Newtonsoft.Json.ReferenceLoopHandling.Ignore);
            builder.Services.AddMemoryCache();
            var connectionString = builder.Configuration.GetConnectionString("Conn")
                ?? builder.Configuration["ConnectionString:Conn"];

            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException("Database connection string 'Conn' is not configured.");
            }

            builder.Services.AddDbContextPool<Context>(options =>
                options.UseSqlServer(connectionString, sqlOptions =>
                    sqlOptions.EnableRetryOnFailure(
                        maxRetryCount: 3,
                        maxRetryDelay: TimeSpan.FromSeconds(3),
                        errorNumbersToAdd: Array.Empty<int>())));
            // Configure Identity Options
            builder.Services.Configure<IdentityOptions>(options =>
            {
                // Mobile profile names may be Arabic. Email remains the unique
                // shared account identifier across mobile and web.
                options.User.AllowedUserNameCharacters = null;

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
            builder.Services.AddHttpClient("Crm", client =>
                {
                    client.Timeout = TimeSpan.FromSeconds(20);
                    client.DefaultRequestHeaders.Accept.ParseAdd("application/json");
                    client.DefaultRequestHeaders.AcceptEncoding.ParseAdd("br");
                    client.DefaultRequestHeaders.AcceptEncoding.ParseAdd("gzip");
                })
                .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
                {
                    AutomaticDecompression = DecompressionMethods.Brotli | DecompressionMethods.GZip,
                    PooledConnectionLifetime = TimeSpan.FromMinutes(10),
                    PooledConnectionIdleTimeout = TimeSpan.FromMinutes(2),
                    MaxConnectionsPerServer = 32
                });
            builder.Services.AddScoped<Mohandseto.Services.FirebaseCustomerAuthService>();
            builder.Services.AddScoped<WhatsAppService>();
            // Shared catalogue published by the CRM; the mobile app is the source of truth.
            builder.Services.AddSingleton<Mohandseto.Services.CrmCatalogService>();
            // Fetches it once at start-up so the first visitor does not wait on the CRM.
            builder.Services.AddHostedService<Mohandseto.Services.CrmCatalogWarmup>();
            // Account standing (role, permissions, suspension) also comes from the CRM.
            // Singleton so its cache is shared; the filter that uses it stays scoped.
            builder.Services.AddSingleton<Mohandseto.Services.SharedAccountStatusService>();
            builder.Services.AddScoped<Mohandseto.Services.SharedAccountGuardFilter>();
            // Publishes this dashboard's content edits back to the CRM, so a change made
            // here reaches the mobile app and the CRM instead of staying in SQL.
            builder.Services.AddScoped<Mohandseto.Services.CrmContentMirror>();
            builder.Services.AddScoped<Mohandseto.Services.CrmBroadcastService>();
            builder.Services.AddSingleton<Mohandseto.Services.CrmVisitTrackingService>();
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
                    var isVersioned = ctx.Context.Request.Query.ContainsKey("v");
                    var durationInSeconds = isVersioned
                        ? 60 * 60 * 24 * 365
                        : 60 * 60 * 24 * 30;
                    var immutable = isVersioned ? ",immutable" : string.Empty;
                    ctx.Context.Response.Headers[HeaderNames.CacheControl] =
                        $"public,max-age={durationInSeconds}{immutable}";
                }
            });

            app.UseRouting();

            app.Use(async (context, next) =>
            {
                var isNewVisit = Mohandseto.Services.CrmVisitTrackingService.ShouldTrack(context)
                    && !context.Request.Cookies.ContainsKey(Mohandseto.Services.CrmVisitTrackingService.CookieName);
                var visitId = isNewVisit ? Guid.NewGuid().ToString("N") : string.Empty;
                if (isNewVisit)
                {
                    context.Response.Cookies.Append(
                        Mohandseto.Services.CrmVisitTrackingService.CookieName,
                        visitId,
                        new CookieOptions
                        {
                            HttpOnly = true,
                            IsEssential = true,
                            Secure = context.Request.IsHttps,
                            SameSite = Microsoft.AspNetCore.Http.SameSiteMode.Lax,
                            MaxAge = TimeSpan.FromMinutes(30)
                        });
                }

                await next();

                if (isNewVisit && context.Response.StatusCode is >= 200 and < 400)
                {
                    var referrerHost = context.Request.GetTypedHeaders().Referer?.Host ?? string.Empty;
                    var tracker = context.RequestServices.GetRequiredService<Mohandseto.Services.CrmVisitTrackingService>();
                    _ = tracker.TrackAsync(visitId, context.Request.Path.Value ?? "/", referrerHost);
                }
            });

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
