using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Mohandseto.Services;

namespace Mohandseto.IntegrationTests;

/// <summary>
/// Exercises the website's actual CRM-integration code (CrmCatalogService,
/// CrmContentMirror) against a real, running CRM — the same HTTP contract the site
/// uses in production, not a mock of it. This is the standing, re-runnable answer to
/// "does a change on this side actually reach the CRM": run `dotnet test` any time to
/// reconfirm, instead of re-reading the C# by hand each time the question comes up.
///
/// What this does NOT cover: it calls the service layer directly, not through
/// AccountController/DashboardController's HTTP actions, so it does not exercise
/// ASP.NET routing, [Authorize], or antiforgery — those would need a real admin
/// session, which this project has no credentials or test-user infrastructure for.
/// What it does prove is real: that SetFavoriteAsync and GetAppUsersAsync — the code
/// this session added to close the favourites and app-user-visibility gaps — actually
/// round-trip against live Firestore through the CRM, not just that they compile.
///
/// Requires the CRM running locally (Crm:BaseUrl, default http://localhost:3000) and
/// Crm:IntegrationKey configured via `dotnet user-secrets set Crm:IntegrationKey <key>`
/// — the same secrets store Mohandseto.csproj itself reads (shared UserSecretsId).
/// </summary>
public sealed class CrmSyncTests : IDisposable
{
    private readonly ServiceProvider provider;
    private readonly CrmCatalogService catalog;
    private readonly CrmContentMirror mirror;
    private readonly IConfiguration configuration;

    public CrmSyncTests()
    {
        configuration = new ConfigurationBuilder()
            .AddUserSecrets("mohandseto-aqar-web-shared-auth")
            .AddEnvironmentVariables()
            .Build();

        var services = new ServiceCollection();
        services.AddHttpClient();
        services.AddMemoryCache();
        services.AddLogging();
        services.AddSingleton(configuration);
        services.AddSingleton<CrmCatalogService>();
        services.AddSingleton<CrmContentMirror>();
        provider = services.BuildServiceProvider();
        catalog = provider.GetRequiredService<CrmCatalogService>();
        mirror = provider.GetRequiredService<CrmContentMirror>();
    }

    public void Dispose() => provider.Dispose();

    private void RequireIntegrationKey()
    {
        if (string.IsNullOrWhiteSpace(configuration["Crm:IntegrationKey"]))
        {
            throw new InvalidOperationException(
                "Crm:IntegrationKey is not configured. Run: " +
                "dotnet user-secrets set \"Crm:IntegrationKey\" \"<key>\" --project Mohandseto.IntegrationTests");
        }
    }

    [Fact]
    public async Task SetFavoriteAsync_sets_then_clears_a_favorite_on_the_live_crm()
    {
        RequireIntegrationKey();
        var propertyId = $"integration-test-{Guid.NewGuid():N}";
        var submission = new CrmFavoriteSubmission
        {
            UserId = $"integration-test-user-{Guid.NewGuid():N}",
            UserName = "Integration Test",
            UserPhone = "01000000000",
            UserEmail = "integration-test@example.com",
            PropertyId = propertyId,
            IsFavorite = true
        };

        var favorited = await catalog.SetFavoriteAsync(submission);
        Assert.True(favorited, "Setting the favorite should succeed against a reachable CRM.");

        submission.IsFavorite = false;
        var unfavorited = await catalog.SetFavoriteAsync(submission);
        Assert.True(unfavorited, "Clearing the favorite should succeed against a reachable CRM.");
    }

    [Fact]
    public async Task GetAppUsersAsync_returns_live_firestore_accounts_without_a_warning()
    {
        RequireIntegrationKey();

        var (users, warning) = await mirror.GetAppUsersAsync();

        Assert.Null(warning);
        Assert.NotNull(users);
        // Not asserting a specific count: the real accounts in Firestore change over
        // time. The point is that the CRM was reachable and returned a well-formed,
        // unwarned response — a broken key or an unreachable CRM would set `warning`.
    }
}
