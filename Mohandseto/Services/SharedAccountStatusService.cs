using Microsoft.Extensions.Caching.Memory;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Mohandseto.Services
{
    /// <summary>
    /// Asks the CRM for the current standing of a shared account.
    ///
    /// The site mirrors role, permissions and suspension flags at sign-in, but a change
    /// made in the CRM afterwards had no way to reach a session that was already open —
    /// a suspended account kept working until its cookie expired eight hours later.
    /// Polling here closes that window.
    ///
    /// Answers are cached briefly because the CRM reads Firestore to serve them, and a
    /// Firestore round trip is expensive; a short window keeps suspension prompt without
    /// making every page view wait on a remote call. When the CRM cannot be reached the
    /// last good answer is reused rather than signing people out over an outage.
    /// </summary>
    public sealed class SharedAccountStatusService
    {
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

        private readonly IHttpClientFactory httpClientFactory;
        private readonly IMemoryCache cache;
        private readonly ILogger<SharedAccountStatusService> logger;
        private readonly string baseUrl;
        private readonly string integrationKey;
        private readonly TimeSpan cacheFor;

        public SharedAccountStatusService(
            IHttpClientFactory httpClientFactory,
            IMemoryCache cache,
            IConfiguration configuration,
            ILogger<SharedAccountStatusService> logger)
        {
            this.httpClientFactory = httpClientFactory;
            this.cache = cache;
            this.logger = logger;
            baseUrl = (configuration["Crm:BaseUrl"] ?? "http://localhost:3000").TrimEnd('/');
            integrationKey = configuration["Crm:IntegrationKey"]?.Trim() ?? string.Empty;
            cacheFor = TimeSpan.FromSeconds(
                Math.Clamp(configuration.GetValue("Crm:AccountStatusCacheSeconds", 120), 30, 900));
        }

        /// <summary>Without a key the CRM refuses account lookups, so do not call it.</summary>
        public bool IsConfigured => !string.IsNullOrWhiteSpace(integrationKey);

        public async Task<SharedAccountStatus?> GetAsync(
            string firebaseUid,
            CancellationToken cancellationToken = default)
        {
            if (!IsConfigured || string.IsNullOrWhiteSpace(firebaseUid)) return null;

            var key = $"crm-account-status:{firebaseUid}";
            if (cache.TryGetValue(key, out SharedAccountStatus? cached) && cached is not null)
            {
                return cached;
            }

            var status = await FetchAsync(firebaseUid, cancellationToken);
            if (status is null)
            {
                // Reuse the previous answer rather than treating an unreachable CRM as a
                // reason to sign anybody out.
                return cache.TryGetValue($"{key}:last", out SharedAccountStatus? stale) ? stale : null;
            }

            cache.Set(key, status, cacheFor);
            cache.Set($"{key}:last", status, TimeSpan.FromHours(6));
            return status;
        }

        /// <summary>Drops the cached answer so a change is picked up on the next request.</summary>
        public void Forget(string firebaseUid)
        {
            if (string.IsNullOrWhiteSpace(firebaseUid)) return;
            cache.Remove($"crm-account-status:{firebaseUid}");
        }

        private async Task<SharedAccountStatus?> FetchAsync(
            string firebaseUid,
            CancellationToken cancellationToken)
        {
            try
            {
                var client = httpClientFactory.CreateClient();
                client.Timeout = TimeSpan.FromSeconds(10);

                using var request = new HttpRequestMessage(
                    HttpMethod.Get,
                    $"{baseUrl}/api/public/web-account?uid={Uri.EscapeDataString(firebaseUid)}");
                request.Headers.TryAddWithoutValidation("x-web-integration-key", integrationKey);

                using var response = await client.SendAsync(request, cancellationToken);

                if (response.StatusCode == HttpStatusCode.NotFound)
                {
                    // The account was deleted in the CRM. Reported as suspended so the
                    // session ends instead of continuing against a record that is gone.
                    return new SharedAccountStatus(
                        AppPermissions.RoleUser, AppPermissions.Empty(), false, false, false);
                }

                if (!response.IsSuccessStatusCode)
                {
                    logger.LogWarning(
                        "CRM account status for {Uid} returned {Status}",
                        firebaseUid,
                        (int)response.StatusCode);
                    return null;
                }

                var envelope = await response.Content.ReadFromJsonAsync<AccountEnvelope>(
                    JsonOptions,
                    cancellationToken);
                var payload = envelope?.Data;
                if (payload is null) return null;

                return new SharedAccountStatus(
                    AppPermissions.NormalizeRole(payload.Role),
                    AppPermissions.Normalize(payload.Permissions),
                    payload.IsActive,
                    payload.IsPhoneBlocked,
                    true);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Could not read CRM account status for {Uid}", firebaseUid);
                return null;
            }
        }

        private sealed record AccountEnvelope([property: JsonPropertyName("data")] AccountPayload? Data);

        private sealed record AccountPayload(
            string? Uid,
            string? Role,
            Dictionary<string, Dictionary<string, bool>>? Permissions,
            bool IsActive,
            bool IsPhoneBlocked);
    }

    public sealed record SharedAccountStatus(
        string Role,
        Dictionary<string, Dictionary<string, bool>> Permissions,
        bool IsActive,
        bool IsPhoneBlocked,
        bool Exists)
    {
        public bool IsSuspended => !Exists || !IsActive || IsPhoneBlocked;
    }
}
