namespace Mohandseto.Services
{
    /// <summary>
    /// Loads the shared catalogue once the site starts, so the first visitor is served from
    /// memory instead of waiting out a round trip to the CRM. Everything after that is
    /// refreshed in the background by <see cref="CrmCatalogService"/>.
    ///
    /// Start-up must not depend on the CRM being up, so this never throws: if the fetch
    /// fails the site simply starts cold and the first request loads the catalogue itself,
    /// exactly as it did before.
    /// </summary>
    public sealed class CrmCatalogWarmup : IHostedService
    {
        private readonly CrmCatalogService catalogService;
        private readonly ILogger<CrmCatalogWarmup> logger;

        public CrmCatalogWarmup(
            CrmCatalogService catalogService,
            ILogger<CrmCatalogWarmup> logger)
        {
            this.catalogService = catalogService;
            this.logger = logger;
        }

        public Task StartAsync(CancellationToken cancellationToken)
        {
            // Not awaited: binding the listening socket should not wait on the CRM.
            _ = Task.Run(async () =>
            {
                try
                {
                    await catalogService.GetCatalogAsync(CancellationToken.None);
                }
                catch (Exception ex)
                {
                    logger.LogWarning(ex, "Could not warm the shared catalogue at start-up");
                }
            }, CancellationToken.None);

            return Task.CompletedTask;
        }

        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
