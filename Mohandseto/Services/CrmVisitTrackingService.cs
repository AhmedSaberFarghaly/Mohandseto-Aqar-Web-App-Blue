using System.Net.Http.Json;

namespace Mohandseto.Services
{
    /// <summary>
    /// Counts a public website session in the same analytics store used by the CRM.
    /// The browser only receives an opaque 30-minute session cookie; the CRM key stays
    /// server-side and no IP address or full referrer URL is persisted.
    /// </summary>
    public sealed class CrmVisitTrackingService
    {
        public const string CookieName = "mohandseto_visit_session";

        private readonly IHttpClientFactory httpClientFactory;
        private readonly IConfiguration configuration;
        private readonly ILogger<CrmVisitTrackingService> logger;

        public CrmVisitTrackingService(
            IHttpClientFactory httpClientFactory,
            IConfiguration configuration,
            ILogger<CrmVisitTrackingService> logger)
        {
            this.httpClientFactory = httpClientFactory;
            this.configuration = configuration;
            this.logger = logger;
        }

        public static bool ShouldTrack(HttpContext context)
        {
            if (!HttpMethods.IsGet(context.Request.Method)) return false;
            var path = context.Request.Path.Value ?? "/";
            if (path.StartsWith("/Dashboard", StringComparison.OrdinalIgnoreCase)
                || path.StartsWith("/Admin", StringComparison.OrdinalIgnoreCase)
                || path.StartsWith("/Account", StringComparison.OrdinalIgnoreCase)
                || path.StartsWith("/api", StringComparison.OrdinalIgnoreCase)) return false;
            var accept = context.Request.Headers.Accept.ToString();
            if (!accept.Contains("text/html", StringComparison.OrdinalIgnoreCase)) return false;
            var agent = context.Request.Headers.UserAgent.ToString();
            return !new[] { "bot", "crawler", "spider", "preview", "facebookexternalhit" }
                .Any(value => agent.Contains(value, StringComparison.OrdinalIgnoreCase));
        }

        public async Task TrackAsync(string visitId, string path, string referrerHost)
        {
            var baseUrl = configuration["Crm:BaseUrl"]?.Trim().TrimEnd('/');
            var integrationKey = configuration["Crm:IntegrationKey"]?.Trim();
            if (string.IsNullOrWhiteSpace(baseUrl) || string.IsNullOrWhiteSpace(integrationKey)) return;

            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Post, $"{baseUrl}/api/public/analytics");
                request.Headers.Add("x-web-integration-key", integrationKey);
                request.Content = JsonContent.Create(new
                {
                    kind = "web_visit",
                    visitId,
                    path = path.StartsWith('/') ? path : "/",
                    referrerHost
                });
                using var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(4));
                var response = await httpClientFactory.CreateClient("Crm").SendAsync(request, cancellation.Token);
                if (!response.IsSuccessStatusCode)
                {
                    logger.LogWarning("CRM visit tracking returned {StatusCode}", response.StatusCode);
                }
            }
            catch (Exception exception)
            {
                // Analytics must never make a public page unavailable.
                logger.LogWarning(exception, "Unable to record website visit in CRM");
            }
        }
    }
}
