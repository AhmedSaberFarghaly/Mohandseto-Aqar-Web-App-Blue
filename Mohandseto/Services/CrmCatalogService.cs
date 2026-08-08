using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Caching.Memory;
using Mohandseto.Models;

namespace Mohandseto.Services
{
    /// <summary>
    /// Reads the shared catalogue published by the CRM at /api/public/catalog.
    ///
    /// The mobile app and this website must show the same content, and the mobile app is
    /// the source of truth. That content lives in Firebase and is served by the CRM; this
    /// site's own SQL database is a separate store, which is why its type filter never
    /// matched the app. Everything read through this service comes from the same place the
    /// app reads, so the two cannot drift.
    ///
    /// The CRM already applies publishing rules for the "web" channel (isVisible,
    /// publishToWeb, status), so nothing here needs to re-filter.
    /// </summary>
    public class CrmCatalogService
    {
        private readonly IHttpClientFactory httpClientFactory;
        private readonly IMemoryCache cache;
        private readonly ILogger<CrmCatalogService> logger;
        private readonly string baseUrl;
        private readonly string integrationKey;
        private readonly TimeSpan catalogFreshness;
        private readonly TimeSpan catalogStaleLifetime;
        private readonly TimeSpan dashboardFreshness;

        // The published catalogue is held in a field rather than IMemoryCache so the common
        // case — a copy that is still fresh — is a single volatile read with no allocation,
        // no lock and no await. Every page and every layout render asks for it, so that path
        // has to stay free.
        private CrmCatalog? publishedCatalog;
        private long publishedAtTicks;
        private long refreshBackoffUntilTicks;
        private bool forceReload;
        private Task<CrmCatalog?>? catalogLoadInFlight;
        private readonly object catalogGate = new();

        private CrmCatalog? dashboardCatalog;
        private long dashboardAtTicks;
        private Task<CrmCatalog?>? dashboardLoadInFlight;
        private readonly object dashboardGate = new();

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            NumberHandling = JsonNumberHandling.AllowReadingFromString
        };

        public CrmCatalogService(
            IHttpClientFactory httpClientFactory,
            IMemoryCache cache,
            IConfiguration configuration,
            ILogger<CrmCatalogService> logger)
        {
            this.httpClientFactory = httpClientFactory;
            this.cache = cache;
            this.logger = logger;
            baseUrl = (configuration["Crm:BaseUrl"] ?? "http://localhost:3000").TrimEnd('/');
            integrationKey = configuration["Crm:IntegrationKey"]?.Trim() ?? string.Empty;
            catalogFreshness = TimeSpan.FromSeconds(
                Math.Clamp(configuration.GetValue("Crm:CatalogCacheSeconds", 60), 0, 900));
            catalogStaleLifetime = TimeSpan.FromMinutes(
                Math.Clamp(configuration.GetValue("Crm:CatalogStaleMinutes", 30), 5, 240));
            dashboardFreshness = TimeSpan.FromSeconds(
                Math.Clamp(configuration.GetValue("Crm:DashboardCacheSeconds", 15), 0, 300));
        }

        /// <summary>
        /// Fetches the whole catalogue. Returns null when the CRM is unreachable so callers
        /// can fall back to their existing data rather than showing an empty site.
        ///
        /// Only the very first request after start-up waits on the CRM. Once a copy exists
        /// it is served straight away and refreshed in the background when it ages out, so
        /// no page view pays for the round trip. Concurrent refreshes collapse into a single
        /// request instead of each caller fetching its own copy.
        /// </summary>
        public Task<CrmCatalog?> GetCatalogAsync(CancellationToken cancellationToken = default)
        {
            var current = Volatile.Read(ref publishedCatalog);
            if (current is not null && !Volatile.Read(ref forceReload))
            {
                var age = Environment.TickCount64 - Volatile.Read(ref publishedAtTicks);
                if (age <= catalogFreshness.TotalMilliseconds)
                {
                    return Task.FromResult<CrmCatalog?>(current);
                }

                if (age <= catalogStaleLifetime.TotalMilliseconds)
                {
                    // Serve what we have and let the refresh happen off the request path.
                    _ = BeginCatalogRefresh();
                    return Task.FromResult<CrmCatalog?>(current);
                }
            }

            return AwaitCatalogAsync(cancellationToken);
        }

        private async Task<CrmCatalog?> AwaitCatalogAsync(CancellationToken cancellationToken)
        {
            // WaitAsync lets this caller give up without cancelling the shared load that the
            // other waiting requests still need.
            return await BeginCatalogRefresh().WaitAsync(cancellationToken);
        }

        private Task<CrmCatalog?> BeginCatalogRefresh()
        {
            lock (catalogGate)
            {
                if (catalogLoadInFlight is { IsCompleted: false })
                {
                    return catalogLoadInFlight;
                }

                // An unreachable CRM must not be hammered once per request; keep serving the
                // last good copy until the backoff window closes.
                if (!Volatile.Read(ref forceReload) &&
                    Environment.TickCount64 < Volatile.Read(ref refreshBackoffUntilTicks))
                {
                    return Task.FromResult(Volatile.Read(ref publishedCatalog));
                }

                // Cleared here, not on success: a failed forced reload must fall back to the
                // normal backoff instead of making every request retry the CRM.
                Volatile.Write(ref forceReload, false);
                catalogLoadInFlight = RefreshCatalogAsync();
                return catalogLoadInFlight;
            }
        }

        private async Task<CrmCatalog?> RefreshCatalogAsync()
        {
            // Deliberately not tied to any caller's token: the result is shared, so one
            // visitor closing their browser must not cancel the load everyone is waiting on.
            var loaded = await LoadCatalogAsync(CancellationToken.None).ConfigureAwait(false);
            if (loaded is not null)
            {
                Volatile.Write(ref publishedAtTicks, Environment.TickCount64);
                Volatile.Write(ref publishedCatalog, loaded);
                Volatile.Write(ref refreshBackoffUntilTicks, 0);
                return loaded;
            }

            Volatile.Write(ref refreshBackoffUntilTicks, Environment.TickCount64 + 15_000);
            return Volatile.Read(ref publishedCatalog);
        }

        /// <summary>
        /// Returns the trusted dashboard snapshot, including hidden and channel-disabled
        /// rows. Public pages must keep using GetCatalogAsync; this method is only for
        /// authenticated dashboard controllers.
        /// </summary>
        public Task<CrmCatalog?> GetDashboardCatalogAsync(
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(integrationKey))
            {
                logger.LogWarning("Cannot load the shared dashboard catalogue: Crm:IntegrationKey is missing");
                return Task.FromResult<CrmCatalog?>(null);
            }

            var current = Volatile.Read(ref dashboardCatalog);
            if (current is not null &&
                Environment.TickCount64 - Volatile.Read(ref dashboardAtTicks)
                    <= dashboardFreshness.TotalMilliseconds)
            {
                return Task.FromResult<CrmCatalog?>(current);
            }

            return AwaitDashboardAsync(cancellationToken);
        }

        private async Task<CrmCatalog?> AwaitDashboardAsync(CancellationToken cancellationToken)
        {
            Task<CrmCatalog?> load;
            lock (dashboardGate)
            {
                load = dashboardLoadInFlight is { IsCompleted: false }
                    ? dashboardLoadInFlight
                    : dashboardLoadInFlight = RefreshDashboardAsync();
            }

            return await load.WaitAsync(cancellationToken);
        }

        private async Task<CrmCatalog?> RefreshDashboardAsync()
        {
            var loaded = await LoadDashboardCatalogAsync(CancellationToken.None).ConfigureAwait(false);
            if (loaded is null)
            {
                // Keep the previous snapshot rather than blanking the dashboard on a blip.
                return Volatile.Read(ref dashboardCatalog);
            }

            Volatile.Write(ref dashboardAtTicks, Environment.TickCount64);
            Volatile.Write(ref dashboardCatalog, loaded);
            return loaded;
        }

        private async Task<CrmCatalog?> LoadDashboardCatalogAsync(
            CancellationToken cancellationToken)
        {
            try
            {
                var client = httpClientFactory.CreateClient("Crm");
                using var request = new HttpRequestMessage(
                    HttpMethod.Get,
                    $"{baseUrl}/api/public/web-content");
                request.Headers.TryAddWithoutValidation("x-web-integration-key", integrationKey);
                using var response = await client.SendAsync(
                    request,
                    HttpCompletionOption.ResponseHeadersRead,
                    cancellationToken);
                if (!response.IsSuccessStatusCode)
                {
                    logger.LogWarning(
                        "Shared dashboard catalogue returned {Status}",
                        (int)response.StatusCode);
                    return null;
                }

                await using var body = await response.Content.ReadAsStreamAsync(cancellationToken);
                var payload = await JsonSerializer.DeserializeAsync<CrmCatalogEnvelope>(
                    body,
                    JsonOptions,
                    cancellationToken);
                NormalizeAssetUrls(payload?.Data);
                return payload?.Data;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Could not load the shared dashboard catalogue");
                return null;
            }
        }

        /// <summary>
        /// Drops the cached copies after this dashboard publishes a write, so the edit is
        /// visible on the next request instead of waiting for the refresh window to close.
        /// </summary>
        public void InvalidateCatalog()
        {
            Volatile.Write(ref forceReload, true);
            Volatile.Write(ref refreshBackoffUntilTicks, 0);
            Volatile.Write(ref dashboardAtTicks, 0);
            Volatile.Write(ref dashboardCatalog, null);
        }

        private async Task<CrmCatalog?> LoadCatalogAsync(CancellationToken cancellationToken)
        {
            try
            {
                var client = httpClientFactory.CreateClient("Crm");
                using var request = new HttpRequestMessage(
                    HttpMethod.Get,
                    $"{baseUrl}/api/public/catalog?channel=web");
                using var response = await client.SendAsync(
                    request,
                    HttpCompletionOption.ResponseHeadersRead,
                    cancellationToken);
                if (!response.IsSuccessStatusCode)
                {
                    logger.LogWarning("CRM catalogue returned {Status}", (int)response.StatusCode);
                    return null;
                }

                await using var body = await response.Content.ReadAsStreamAsync(cancellationToken);
                var payload = await JsonSerializer.DeserializeAsync<CrmCatalogEnvelope>(
                    body,
                    JsonOptions,
                    cancellationToken);
                NormalizeAssetUrls(payload?.Data);
                return payload?.Data;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Could not reach the CRM catalogue at {BaseUrl}", baseUrl);
                return null;
            }
        }

        private void NormalizeAssetUrls(CrmCatalog? catalog)
        {
            if (catalog is null) return;

            foreach (var map in catalog.Maps ?? Enumerable.Empty<CrmMap>())
            {
                map.FileUrl = ToAbsoluteCrmUrl(map.FileUrl);
            }

            foreach (var property in catalog.Properties ?? Enumerable.Empty<CrmProperty>())
            {
                property.Images = property.Images?
                    .Select(ToAbsoluteCrmUrl)
                    .OfType<string>()
                    .Where(url => !string.IsNullOrWhiteSpace(url))
                    .ToList();
                property.VideoUrl = ToAbsoluteCrmUrl(property.VideoUrl);
                property.LocationImageUrl = ToAbsoluteCrmUrl(property.LocationImageUrl);
            }
        }

        private string? ToAbsoluteCrmUrl(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return value;
            }

            var trimmedValue = value.Trim();
            if (Uri.TryCreate(trimmedValue, UriKind.Absolute, out _))
            {
                return trimmedValue;
            }

            if (trimmedValue.StartsWith("//", StringComparison.Ordinal))
            {
                return $"{new Uri(baseUrl).Scheme}:{trimmedValue}";
            }

            return $"{baseUrl}/{trimmedValue.TrimStart('/')}";
        }

        public async Task<List<CrmPublicPurchaseRequest>> GetPublicPurchaseRequestsAsync(
            string? viewerId,
            CancellationToken cancellationToken = default)
        {
            try
            {
                using var request = new HttpRequestMessage(
                    HttpMethod.Get,
                    $"{baseUrl}/api/public/purchase-requests");
                AddIntegrationHeaders(request);
                if (!string.IsNullOrWhiteSpace(viewerId))
                {
                    request.Headers.TryAddWithoutValidation("x-web-viewer-id", viewerId);
                }

                var client = httpClientFactory.CreateClient("Crm");
                using var response = await client.SendAsync(
                    request,
                    HttpCompletionOption.ResponseHeadersRead,
                    cancellationToken);
                if (!response.IsSuccessStatusCode)
                {
                    throw await CreateIntegrationExceptionAsync(response, cancellationToken);
                }

                var envelope = await response.Content.ReadFromJsonAsync<CrmPublicPurchaseRequestsEnvelope>(
                    JsonOptions,
                    cancellationToken);
                return envelope?.Data ?? new List<CrmPublicPurchaseRequest>();
            }
            catch (CrmIntegrationException)
            {
                throw;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Could not load public purchase requests from the CRM");
                throw new CrmIntegrationException(
                    "تعذر الاتصال بمركز الطلبات الآن. حاول مرة أخرى بعد قليل.",
                    ex);
            }
        }

        public Task SubmitMarketingAsync(
            CrmMarketingSubmission submission,
            CancellationToken cancellationToken = default) =>
            PostSubmissionAsync(submission, cancellationToken);

        public Task SubmitPurchaseAsync(
            CrmPurchaseSubmission submission,
            CancellationToken cancellationToken = default) =>
            PostSubmissionAsync(submission, cancellationToken);

        public Task SubmitBookingAsync(
            CrmBookingSubmission submission,
            CancellationToken cancellationToken = default) =>
            PostSubmissionAsync(submission, cancellationToken);

        public Task TogglePurchaseInterestAsync(
            CrmInterestSubmission submission,
            CancellationToken cancellationToken = default) =>
            PostSubmissionAsync(submission, cancellationToken);

        /// <summary>
        /// Mirrors a website favorite into Firestore so the CRM's "most favorited"
        /// reporting (and the app) see it too — previously this only ever wrote to the
        /// local FavoriteProperties table. Best-effort and silent to the customer: a
        /// heart-icon click should never surface a CRM connectivity error, so a failure
        /// is logged and swallowed rather than thrown. The bool return exists for
        /// callers that do want to know (the integration tests), not for AccountController,
        /// which intentionally ignores it.
        /// </summary>
        public async Task<bool> SetFavoriteAsync(
            CrmFavoriteSubmission submission,
            CancellationToken cancellationToken = default)
        {
            try
            {
                await PostSubmissionAsync(submission, cancellationToken);
                return true;
            }
            catch (CrmIntegrationException ex)
            {
                logger.LogWarning(ex, "Could not mirror favorite to the CRM for property {PropertyId}", submission.PropertyId);
                return false;
            }
        }

        private async Task PostSubmissionAsync<T>(
            T submission,
            CancellationToken cancellationToken)
        {
            try
            {
                using var request = new HttpRequestMessage(
                    HttpMethod.Post,
                    $"{baseUrl}/api/public/submissions")
                {
                    Content = JsonContent.Create(submission, options: JsonOptions)
                };
                AddIntegrationHeaders(request);

                var client = httpClientFactory.CreateClient("Crm");
                using var response = await client.SendAsync(
                    request,
                    HttpCompletionOption.ResponseHeadersRead,
                    cancellationToken);
                if (!response.IsSuccessStatusCode)
                {
                    throw await CreateIntegrationExceptionAsync(response, cancellationToken);
                }
            }
            catch (CrmIntegrationException)
            {
                throw;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Could not submit website data to the CRM");
                throw new CrmIntegrationException(
                    "تعذر إرسال الطلب إلى الـCRM الآن. حاول مرة أخرى بعد قليل.",
                    ex);
            }
        }

        private void AddIntegrationHeaders(HttpRequestMessage request)
        {
            if (!string.IsNullOrWhiteSpace(integrationKey))
            {
                request.Headers.TryAddWithoutValidation("x-web-integration-key", integrationKey);
            }
        }

        private static async Task<CrmIntegrationException> CreateIntegrationExceptionAsync(
            HttpResponseMessage response,
            CancellationToken cancellationToken)
        {
            CrmErrorEnvelope? error = null;
            try
            {
                error = await response.Content.ReadFromJsonAsync<CrmErrorEnvelope>(
                    JsonOptions,
                    cancellationToken);
            }
            catch
            {
                // The public website should receive a stable Arabic message even when
                // an upstream proxy returns HTML instead of the expected JSON body.
            }

            var message = error?.Code switch
            {
                "MARKETING_DISABLED" => "استقبال طلبات التسويق متوقف مؤقتًا من لوحة الـCRM.",
                "PURCHASE_DISABLED" => "استقبال طلبات الشراء متوقف مؤقتًا من لوحة الـCRM.",
                "BOOKING_DATE_INVALID" => "اختر موعد معاينة في المستقبل.",
                "PROPERTY_NOT_AVAILABLE" => "هذا العقار لم يعد متاحًا للحجز.",
                "PURCHASE_REQUEST_NOT_AVAILABLE" => "طلب الشراء لم يعد متاحًا.",
                "RATE_LIMITED" => "تم إرسال طلبات كثيرة في وقت قصير. حاول مرة أخرى بعد قليل.",
                _ => "لم يتمكن الـCRM من حفظ الطلب. راجع البيانات وحاول مرة أخرى."
            };
            return new CrmIntegrationException(message, statusCode: (int)response.StatusCode);
        }

        /// <summary>Distinct, ordered property type names — what the filter dropdown needs.</summary>
        public async Task<List<string>> GetTypeNamesAsync(CancellationToken cancellationToken = default)
        {
            var catalog = await GetCatalogAsync(cancellationToken);
            if (catalog?.Types == null) return new List<string>();
            return catalog.Types
                .Where(t => !string.IsNullOrWhiteSpace(t.Name))
                .OrderBy(t => t.Order)
                .Select(t => t.Name!)
                .Distinct()
                .ToList();
        }

        public async Task<List<string>> GetRegionNamesAsync(CancellationToken cancellationToken = default)
        {
            var catalog = await GetCatalogAsync(cancellationToken);
            if (catalog?.Regions == null) return new List<string>();
            return catalog.Regions
                .Where(r => !string.IsNullOrWhiteSpace(r.Name))
                .OrderBy(r => r.Order)
                .Select(r => r.Name!)
                .Distinct()
                .ToList();
        }

        /// <summary>
        /// "Target" here is the same concept as OfferType (بيع/إيجار) — see
        /// CrmProperty.ToAqar(), which maps the CRM's single "target" value onto both
        /// the local Target string and the local OfferType.Name.
        /// </summary>
        public async Task<List<string>> GetTargetNamesAsync(CancellationToken cancellationToken = default)
        {
            var catalog = await GetCatalogAsync(cancellationToken);
            if (catalog?.Targets == null) return new List<string>();
            return catalog.Targets
                .Where(t => !string.IsNullOrWhiteSpace(t.Name))
                .OrderBy(t => t.Order)
                .Select(t => t.Name!)
                .Distinct()
                .ToList();
        }

        public async Task<List<string>> GetStatusNamesAsync(CancellationToken cancellationToken = default)
        {
            var catalog = await GetCatalogAsync(cancellationToken);
            if (catalog?.Statuses == null) return new List<string>();
            return catalog.Statuses
                .Where(s => !string.IsNullOrWhiteSpace(s.Name))
                .OrderBy(s => s.Order)
                .Select(s => s.Name!)
                .Distinct()
                .ToList();
        }

        public async Task<List<string>> GetPartnerNamesAsync(CancellationToken cancellationToken = default)
        {
            var catalog = await GetCatalogAsync(cancellationToken);
            if (catalog?.Partners == null) return new List<string>();
            return catalog.Partners
                .Where(p => !string.IsNullOrWhiteSpace(p.Name))
                .OrderBy(p => p.Order)
                .Select(p => p.Name!)
                .Distinct()
                .ToList();
        }
    }

    public class CrmCatalogEnvelope
    {
        [JsonPropertyName("data")] public CrmCatalog? Data { get; set; }
    }

    public class CrmCatalog
    {
        [JsonPropertyName("properties")] public List<CrmProperty>? Properties { get; set; }
        [JsonPropertyName("types")] public List<CrmLookup>? Types { get; set; }
        [JsonPropertyName("regions")] public List<CrmLookup>? Regions { get; set; }
        [JsonPropertyName("targets")] public List<CrmLookup>? Targets { get; set; }
        [JsonPropertyName("statuses")] public List<CrmLookup>? Statuses { get; set; }
        [JsonPropertyName("partners")] public List<CrmLookup>? Partners { get; set; }
        [JsonPropertyName("slides")] public List<CrmSlide>? Slides { get; set; }
        [JsonPropertyName("mainSlides")] public List<CrmSlide>? MainSlides { get; set; }
        [JsonPropertyName("sideSlides")] public List<CrmSlide>? SideSlides { get; set; }
        [JsonPropertyName("offers")] public List<CrmSlide>? Offers { get; set; }
        [JsonPropertyName("categories")] public List<CrmLookup>? Categories { get; set; }
        [JsonPropertyName("units")] public List<CrmLookup>? Units { get; set; }
        [JsonPropertyName("supplies")] public List<CrmSupply>? Supplies { get; set; }
        [JsonPropertyName("maps")] public List<CrmMap>? Maps { get; set; }
        [JsonPropertyName("settings")] public CrmPublicSettings? Settings { get; set; }
        [JsonPropertyName("experience")] public CrmExperience? Experience { get; set; }

        // A catalogue instance is immutable once loaded, so everything derived from it is
        // built once and shared by every request that sees this instance. A refresh produces
        // a new instance, which drops these with it.
        private List<Aqar>? projectedAqars;
        private Dictionary<string, CrmProperty>? propertiesById;
        private Dictionary<string, string>? typeNames;
        private Dictionary<string, string>? regionNames;
        private Dictionary<string, string>? targetNames;
        private Dictionary<string, string>? partnerNames;
        private HashSet<string>? featuredIds;

        /// <summary>
        /// The catalogue as the site's own <see cref="Aqar"/> shape. Built once per loaded
        /// catalogue — this used to re-allocate every property on every page view.
        /// Treat the result as read-only; it is shared across requests.
        /// </summary>
        public List<Aqar> ToAqars()
        {
            // A race just means two threads build the same list and one wins; the reference
            // assignment is atomic, so no caller can observe a half-built list.
            return projectedAqars ??= (Properties ?? new List<CrmProperty>())
                .Select(property => property.ToAqar(this))
                .ToList();
        }

        /// <summary>Single property by catalogue id, without scanning the whole list.</summary>
        public CrmProperty? FindProperty(string? id)
        {
            if (string.IsNullOrWhiteSpace(id)) return null;

            propertiesById ??= BuildPropertyIndex(Properties);
            return propertiesById.TryGetValue(id, out var property) ? property : null;
        }

        /// <summary>
        /// Origin of the first published image, used by the layout to preconnect. Resolved
        /// once instead of scanning every property's images on each page render.
        /// </summary>
        public string? MediaOrigin
        {
            get
            {
                if (mediaOriginResolved) return mediaOrigin;

                var firstMedia = Slides?
                        .FirstOrDefault(slide => !string.IsNullOrWhiteSpace(slide.ImageUrl))?.ImageUrl
                    ?? Properties?
                        .SelectMany(property => property.Images ?? new List<string>())
                        .FirstOrDefault(image => !string.IsNullOrWhiteSpace(image));

                mediaOrigin = Uri.TryCreate(firstMedia, UriKind.Absolute, out var uri)
                    ? uri.GetLeftPart(UriPartial.Authority)
                    : null;
                mediaOriginResolved = true;
                return mediaOrigin;
            }
        }

        private string? mediaOrigin;
        private bool mediaOriginResolved;

        public bool IsFeatured(string? catalogId) =>
            !string.IsNullOrWhiteSpace(catalogId) &&
            (featuredIds ??= BuildFeaturedIndex(Settings)).Contains(catalogId);

        public string ResolveType(string? value) =>
            Resolve(typeNames ??= BuildLookupIndex(Types), value);

        public string ResolveRegion(string? value) =>
            Resolve(regionNames ??= BuildLookupIndex(Regions), value);

        public string ResolveTarget(string? value) =>
            Resolve(targetNames ??= BuildLookupIndex(Targets), value);

        public string ResolvePartner(string? value) =>
            Resolve(partnerNames ??= BuildLookupIndex(Partners), value);

        private static string Resolve(Dictionary<string, string> index, string? value)
        {
            if (string.IsNullOrWhiteSpace(value)) return string.Empty;
            return index.TryGetValue(value, out var name) ? name : value.Trim();
        }

        /// <summary>
        /// Maps both the id and the name of every lookup to its display name. Ids and names
        /// are added in list order so the first match still wins, matching the linear scan
        /// this replaced.
        /// </summary>
        private static Dictionary<string, string> BuildLookupIndex(IEnumerable<CrmLookup>? items)
        {
            var index = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var item in items ?? Enumerable.Empty<CrmLookup>())
            {
                var name = item.Name?.Trim();
                if (string.IsNullOrEmpty(name)) continue;

                if (!string.IsNullOrWhiteSpace(item.Id)) index.TryAdd(item.Id, name);
                index.TryAdd(name, name);
            }
            return index;
        }

        private static Dictionary<string, CrmProperty> BuildPropertyIndex(
            IEnumerable<CrmProperty>? items)
        {
            var index = new Dictionary<string, CrmProperty>(StringComparer.Ordinal);
            foreach (var item in items ?? Enumerable.Empty<CrmProperty>())
            {
                if (!string.IsNullOrWhiteSpace(item.Id)) index.TryAdd(item.Id, item);
            }
            return index;
        }

        private static HashSet<string> BuildFeaturedIndex(CrmPublicSettings? settings) =>
            (settings?.FeaturedPropertyIds ?? new List<string>())
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    public class CrmLookup
    {
        [JsonPropertyName("id")] public string? Id { get; set; }
        [JsonPropertyName("name")] public string? Name { get; set; }
        [JsonPropertyName("order")] public int Order { get; set; }
        [JsonPropertyName("isActive")] public bool IsActive { get; set; } = true;
        [JsonPropertyName("isVisible")] public bool IsVisible { get; set; } = true;
        [JsonPropertyName("publishToApp")] public bool PublishToApp { get; set; } = true;
        [JsonPropertyName("publishToWeb")] public bool PublishToWeb { get; set; } = true;
        public int DisplayOrder => Order;
    }

    public class CrmProperty
    {
        [JsonPropertyName("id")] public string? Id { get; set; }
        [JsonPropertyName("noOfAqar")] public int NoOfAqar { get; set; }
        [JsonPropertyName("title")] public string? Title { get; set; }
        /// <summary>Lookup ids, resolved to names via the Types/Regions/Targets lists.</summary>
        [JsonPropertyName("type")] public string? Type { get; set; }
        [JsonPropertyName("region")] public string? Region { get; set; }
        [JsonPropertyName("target")] public string? Target { get; set; }
        [JsonPropertyName("area")] public double Area { get; set; }
        [JsonPropertyName("minPrice")] public double MinPrice { get; set; }
        [JsonPropertyName("pricePerMeter")] public double PricePerMeter { get; set; }
        [JsonPropertyName("noOfRooms")] public int NoOfRooms { get; set; }
        [JsonPropertyName("noOfBaths")] public int NoOfBaths { get; set; }
        [JsonPropertyName("noOfHalls")] public int NoOfHalls { get; set; }
        [JsonPropertyName("description")] public string? Description { get; set; }
        [JsonPropertyName("benefit")] public string? Benefit { get; set; }
        [JsonPropertyName("images")] public List<string>? Images { get; set; }
        [JsonPropertyName("videoUrl")] public string? VideoUrl { get; set; }
        [JsonPropertyName("locationImageUrl")] public string? LocationImageUrl { get; set; }
        [JsonPropertyName("partnerId")] public string? PartnerId { get; set; }
        [JsonPropertyName("status")] public string? Status { get; set; }
        [JsonPropertyName("featured")] public bool Featured { get; set; }
        [JsonPropertyName("isFeatured")] public bool IsFeatured { get; set; }
        [JsonPropertyName("sortOrder")] public int SortOrder { get; set; }
        [JsonPropertyName("isVisible")] public bool IsVisible { get; set; } = true;
        [JsonPropertyName("publishToApp")] public bool PublishToApp { get; set; } = true;
        [JsonPropertyName("publishToWeb")] public bool PublishToWeb { get; set; } = true;
        [JsonPropertyName("seoTitle")] public string? SeoTitle { get; set; }
        [JsonPropertyName("seoDescription")] public string? SeoDescription { get; set; }

        public Aqar ToAqar(CrmCatalog catalog)
        {
            var catalogImages = (Images ?? new List<string>())
                .Where(image => !string.IsNullOrWhiteSpace(image))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            var imageValues = catalogImages
                .Take(8)
                .Concat(Enumerable.Repeat(string.Empty, 8))
                .Take(8)
                .ToArray();
            var targetName = catalog.ResolveTarget(Target);

            return new Aqar
            {
                Id = NoOfAqar,
                CatalogId = Id,
                CatalogTitle = Title,
                CatalogImages = catalogImages,
                CatalogLocationImageUrl = LocationImageUrl,
                CatalogIsVisible = IsVisible,
                CatalogPublishToApp = PublishToApp,
                CatalogPublishToWeb = PublishToWeb,
                CatalogStatus = Status ?? "active",
                NoOfAqar = NoOfAqar,
                Target = targetName,
                Area = SafeInt(Area),
                Region = catalog.ResolveRegion(Region),
                NoOfRooms = NoOfRooms,
                NOOfBaths = NoOfBaths,
                NoOfHalls = NoOfHalls,
                MeterPrice = SafeInt(PricePerMeter),
                Price = SafeInt(MinPrice),
                Benefit = Benefit,
                Description = Description,
                Image1 = imageValues[0],
                Image2 = imageValues[1],
                Image3 = imageValues[2],
                Image4 = imageValues[3],
                Image5 = imageValues[4],
                Image6 = imageValues[5],
                Image7 = imageValues[6],
                Image8 = imageValues[7],
                VideoFile = VideoUrl ?? string.Empty,
                IsFeatured = Featured || IsFeatured || catalog.IsFeatured(Id),
                TypeRank = SortOrder,
                TargetRank = SortOrder,
                RegionRank = SortOrder,
                TypesOfAqar = new TypesOfAqar { Name = catalog.ResolveType(Type) },
                offerType = new OfferType { Name = targetName },
                state = new States { Name = Status ?? "active" },
                partners = string.IsNullOrWhiteSpace(PartnerId)
                    ? null
                    : new OurParteners
                    {
                        Name = catalog.ResolvePartner(PartnerId),
                        CompanyName = catalog.ResolvePartner(PartnerId)
                    }
            };
        }

        private static int SafeInt(double value)
        {
            if (value <= 0) return 0;
            return value >= int.MaxValue ? int.MaxValue : Convert.ToInt32(Math.Round(value));
        }
    }

    public class CrmSlide
    {
        [JsonPropertyName("id")] public string? Id { get; set; }
        [JsonPropertyName("title")] public string? Title { get; set; }
        [JsonPropertyName("description")] public string? Description { get; set; }
        [JsonPropertyName("imageUrl")] public string? ImageUrl { get; set; }
        [JsonPropertyName("placement")] public string? Placement { get; set; }
        [JsonPropertyName("targetType")] public string? TargetType { get; set; }
        [JsonPropertyName("targetId")] public string? TargetId { get; set; }
        [JsonPropertyName("targetUrl")] public string? TargetUrl { get; set; }
        [JsonPropertyName("order")] public int Order { get; set; }
        [JsonPropertyName("isActive")] public bool IsActive { get; set; } = true;
        [JsonPropertyName("publishToApp")] public bool PublishToApp { get; set; } = true;
        [JsonPropertyName("publishToWeb")] public bool PublishToWeb { get; set; } = true;
    }

    public class CrmSupply
    {
        [JsonPropertyName("id")] public string? Id { get; set; }
        [JsonPropertyName("name")] public string? Name { get; set; }
        [JsonPropertyName("description")] public string? Description { get; set; }
        [JsonPropertyName("category")] public string? Category { get; set; }
        [JsonPropertyName("unit")] public string? Unit { get; set; }
        [JsonPropertyName("price")] public double Price { get; set; }
        [JsonPropertyName("change")] public double Change { get; set; }
        [JsonPropertyName("image")] public string? Image { get; set; }
        [JsonPropertyName("order")] public int Order { get; set; }
        [JsonPropertyName("isVisible")] public bool IsVisible { get; set; } = true;
        [JsonPropertyName("publishToApp")] public bool PublishToApp { get; set; } = true;
        [JsonPropertyName("publishToWeb")] public bool PublishToWeb { get; set; } = true;
        [JsonPropertyName("priceHistory")] public List<CrmSupplyPriceChange>? PriceHistory { get; set; }

        /// <summary>Rate of the latest price move as a percentage of the price before it, for display next to the raw currency change.</summary>
        public double? LatestChangeRatePercent
        {
            get
            {
                var basePrice = Price - Change;
                return basePrice > 0 ? Change / basePrice * 100 : null;
            }
        }
    }

    public class CrmSupplyPriceChange
    {
        [JsonPropertyName("oldPrice")] public double OldPrice { get; set; }
        [JsonPropertyName("newPrice")] public double NewPrice { get; set; }
        [JsonPropertyName("change")] public double Change { get; set; }
        [JsonPropertyName("changedAt")] public string? ChangedAt { get; set; }
        [JsonPropertyName("source")] public string? Source { get; set; }

        public double? RatePercent => OldPrice > 0 ? Change / OldPrice * 100 : null;
    }

    public class CrmMap
    {
        [JsonPropertyName("id")] public string? Id { get; set; }
        [JsonPropertyName("name")] public string? Name { get; set; }
        [JsonPropertyName("fileName")] public string? FileName { get; set; }
        [JsonPropertyName("fileUrl")] public string? FileUrl { get; set; }
        [JsonPropertyName("fileSizeBytes")] public long FileSizeBytes { get; set; }
        [JsonPropertyName("order")] public int Order { get; set; }
        [JsonPropertyName("isVisible")] public bool IsVisible { get; set; } = true;
        [JsonPropertyName("publishToApp")] public bool PublishToApp { get; set; } = true;
        [JsonPropertyName("publishToWeb")] public bool PublishToWeb { get; set; } = true;
    }

    public class CrmPublicSettings
    {
        [JsonPropertyName("id")] public string Id { get; set; } = "public";
        [JsonPropertyName("companyName")] public string CompanyName { get; set; } = "مهندسيتو عقار";
        [JsonPropertyName("phone")] public string Phone { get; set; } = string.Empty;
        [JsonPropertyName("whatsapp")] public string Whatsapp { get; set; } = string.Empty;
        [JsonPropertyName("email")] public string Email { get; set; } = string.Empty;
        [JsonPropertyName("address")] public string Address { get; set; } = string.Empty;
        [JsonPropertyName("about")] public string About { get; set; } = string.Empty;
        [JsonPropertyName("homeTitle")] public string HomeTitle { get; set; } = "ابحث عن عقارك بسهولة";
        [JsonPropertyName("homeSubtitle")] public string HomeSubtitle { get; set; } = "أفضل الفرص العقارية في مدينة السادات";
        [JsonPropertyName("maintenanceModeWeb")] public bool MaintenanceModeWeb { get; set; }
        [JsonPropertyName("maintenanceModeApp")] public bool MaintenanceModeApp { get; set; }
        [JsonPropertyName("allowNewRegistrations")] public bool AllowNewRegistrations { get; set; } = true;
        [JsonPropertyName("allowMarketingRequests")] public bool AllowMarketingRequests { get; set; } = true;
        [JsonPropertyName("allowPurchaseRequests")] public bool AllowPurchaseRequests { get; set; } = true;
        [JsonPropertyName("featuredPropertyIds")] public List<string> FeaturedPropertyIds { get; set; } = new();
        [JsonPropertyName("homeShowMainSlider")] public bool HomeShowMainSlider { get; set; } = true;
        [JsonPropertyName("homeShowSideSlider")] public bool HomeShowSideSlider { get; set; }
        [JsonPropertyName("homeShowFeatured")] public bool HomeShowFeatured { get; set; } = true;
        [JsonPropertyName("homeShowOffers")] public bool HomeShowOffers { get; set; } = true;
        [JsonPropertyName("homeShowCategories")] public bool HomeShowCategories { get; set; } = true;
        [JsonPropertyName("homeShowSupplies")] public bool HomeShowSupplies { get; set; }
        [JsonPropertyName("homeShowMaps")] public bool HomeShowMaps { get; set; }
        [JsonPropertyName("homePropertyCardStyle")] public string HomePropertyCardStyle { get; set; } = "grid";
        [JsonPropertyName("homePropertyColumns")] public int HomePropertyColumns { get; set; } = 2;
        [JsonPropertyName("homeSectionOrder")] public List<string> HomeSectionOrder { get; set; } =
            new() { "main-slider", "side-slider", "categories", "featured", "offers", "supplies", "maps" };
    }

    /// <summary>
    /// Channel-specific page composition calculated by the CRM. Property ids are
    /// already filtered and sorted there, so the website only has to render them.
    /// </summary>
    public class CrmExperience
    {
        [JsonPropertyName("version")] public int Version { get; set; } = 1;
        [JsonPropertyName("channel")] public string Channel { get; set; } = "web";
        [JsonPropertyName("footer")] public CrmExperienceFooter Footer { get; set; } = new();
        [JsonPropertyName("pages")] public CrmExperiencePages Pages { get; set; } = new();
    }

    public class CrmExperienceFooter
    {
        [JsonPropertyName("enabled")] public bool Enabled { get; set; } = true;
        [JsonPropertyName("style")] public string Style { get; set; } = "full";
        [JsonPropertyName("showContact")] public bool ShowContact { get; set; } = true;
        [JsonPropertyName("showSocial")] public bool ShowSocial { get; set; } = true;
        [JsonPropertyName("showNewsletter")] public bool ShowNewsletter { get; set; }
    }

    public class CrmExperiencePages
    {
        [JsonPropertyName("home")] public CrmExperiencePage Home { get; set; } = new();
        [JsonPropertyName("properties")] public CrmExperiencePage Properties { get; set; } = new();
        [JsonPropertyName("supplies")] public CrmExperiencePage Supplies { get; set; } = new();
    }

    public class CrmExperiencePage
    {
        [JsonPropertyName("enabled")] public bool Enabled { get; set; } = true;
        [JsonPropertyName("sections")] public List<CrmExperienceSection> Sections { get; set; } = new();

        public CrmExperienceSection? Find(string id, string? kind = null) =>
            Sections.FirstOrDefault(item => string.Equals(item.Id, id, StringComparison.OrdinalIgnoreCase))
            ?? (kind is null ? null : Sections.FirstOrDefault(item => string.Equals(item.Kind, kind, StringComparison.OrdinalIgnoreCase)));
    }

    public class CrmExperienceSection
    {
        [JsonPropertyName("id")] public string Id { get; set; } = string.Empty;
        [JsonPropertyName("kind")] public string Kind { get; set; } = string.Empty;
        [JsonPropertyName("title")] public string Title { get; set; } = string.Empty;
        [JsonPropertyName("subtitle")] public string Subtitle { get; set; } = string.Empty;
        [JsonPropertyName("enabled")] public bool Enabled { get; set; } = true;
        [JsonPropertyName("showTitle")] public bool ShowTitle { get; set; } = true;
        [JsonPropertyName("style")] public string Style { get; set; } = "cards";
        [JsonPropertyName("columns")] public int Columns { get; set; } = 2;
        [JsonPropertyName("maxItems")] public int MaxItems { get; set; } = 10;
        [JsonPropertyName("accentColor")] public string AccentColor { get; set; } = "#1e56a0";
        [JsonPropertyName("resolvedPropertyIds")] public List<string> ResolvedPropertyIds { get; set; } = new();
    }

    public class CrmMarketingSubmission
    {
        public string Kind { get; set; } = "marketing";
        public string UserId { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public string UserPhone { get; set; } = string.Empty;
        public string UserEmail { get; set; } = string.Empty;
        public string UserAddress { get; set; } = string.Empty;
        public int PropertyNo { get; set; }
        public string Type { get; set; } = string.Empty;
        public string Target { get; set; } = string.Empty;
        public string Region { get; set; } = string.Empty;
        public double Area { get; set; }
        public double Price { get; set; }
        public int Rooms { get; set; }
        public string PlotNumber { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
    }

    public class CrmPurchaseSubmission
    {
        public string Kind { get; set; } = "purchase";
        public string UserId { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public string UserPhone { get; set; } = string.Empty;
        public string UserEmail { get; set; } = string.Empty;
        public string Region { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public string Target { get; set; } = string.Empty;
        public double? MinBudget { get; set; }
        public double? MaxBudget { get; set; }
        public double? MinArea { get; set; }
        public string Description { get; set; } = string.Empty;
    }

    public class CrmBookingSubmission
    {
        public string Kind { get; set; } = "booking";
        public string UserId { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public string UserPhone { get; set; } = string.Empty;
        public string UserEmail { get; set; } = string.Empty;
        public string PropertyId { get; set; } = string.Empty;
        public string BookingDateTime { get; set; } = string.Empty;
        public string Notes { get; set; } = string.Empty;
    }

    public class CrmFavoriteSubmission
    {
        public string Kind { get; set; } = "favorite";
        public string UserId { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public string UserPhone { get; set; } = string.Empty;
        public string UserEmail { get; set; } = string.Empty;
        public string PropertyId { get; set; } = string.Empty;
        public bool IsFavorite { get; set; }
    }

    public class CrmInterestSubmission
    {
        public string Kind { get; set; } = "interest";
        public string UserId { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public string UserPhone { get; set; } = string.Empty;
        public string UserEmail { get; set; } = string.Empty;
        public string RequestId { get; set; } = string.Empty;
    }

    public class CrmPublicPurchaseRequestsEnvelope
    {
        [JsonPropertyName("data")] public List<CrmPublicPurchaseRequest>? Data { get; set; }
    }

    public class CrmPublicPurchaseRequest
    {
        [JsonPropertyName("id")] public string Id { get; set; } = string.Empty;
        [JsonPropertyName("propertyDetails")] public string PropertyDetails { get; set; } = string.Empty;
        [JsonPropertyName("region")] public string Region { get; set; } = string.Empty;
        [JsonPropertyName("type")] public string Type { get; set; } = string.Empty;
        [JsonPropertyName("target")] public string Target { get; set; } = string.Empty;
        [JsonPropertyName("minBudget")] public double? MinBudget { get; set; }
        [JsonPropertyName("maxBudget")] public double? MaxBudget { get; set; }
        [JsonPropertyName("minArea")] public double? MinArea { get; set; }
        [JsonPropertyName("adminNote")] public string AdminNote { get; set; } = string.Empty;
        [JsonPropertyName("createdAt")] public string CreatedAt { get; set; } = string.Empty;
        [JsonPropertyName("interestedCount")] public int InterestedCount { get; set; }
        [JsonPropertyName("isInterested")] public bool IsInterested { get; set; }

        public string CreatedAtDisplay =>
            DateTimeOffset.TryParse(CreatedAt, out var value)
                ? value.ToLocalTime().ToString("yyyy-MM-dd")
                : "-";
    }

    public class CrmErrorEnvelope
    {
        [JsonPropertyName("error")] public string? Error { get; set; }
        [JsonPropertyName("code")] public string? Code { get; set; }
    }

    public class CrmIntegrationException : Exception
    {
        public int? StatusCode { get; }

        public CrmIntegrationException(string message, Exception? innerException = null, int? statusCode = null)
            : base(message, innerException)
        {
            StatusCode = statusCode;
        }
    }
}
