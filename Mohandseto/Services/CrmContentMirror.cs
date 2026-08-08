using System.Net.Http.Json;
using System.Text.Json;

namespace Mohandseto.Services
{
    /// <summary>
    /// Publishes a change made in this dashboard to the CRM, which holds the shared
    /// catalogue in Firestore.
    ///
    /// The CRM's dashboard and the mobile app's dashboard both write to Firestore
    /// already, so a change in either shows up in the other. This dashboard wrote only
    /// to SQL, which made it the one place whose edits nobody else could see. Mirroring
    /// here means any of the three can drive the whole group.
    ///
    /// The local SQL row is still written first and remains what this site renders from;
    /// this is a publish step layered on top, not a replacement. That ordering matters:
    /// if the CRM is unreachable the local edit still stands and the operator is told the
    /// change has not been shared yet, rather than losing their work.
    /// </summary>
    public sealed class CrmContentMirror
    {
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

        private readonly IHttpClientFactory httpClientFactory;
        private readonly ILogger<CrmContentMirror> logger;
        private readonly CrmCatalogService catalog;
        private readonly string baseUrl;
        private readonly string integrationKey;

        public CrmContentMirror(
            IHttpClientFactory httpClientFactory,
            IConfiguration configuration,
            CrmCatalogService catalog,
            ILogger<CrmContentMirror> logger)
        {
            this.httpClientFactory = httpClientFactory;
            this.logger = logger;
            this.catalog = catalog;
            baseUrl = (configuration["Crm:BaseUrl"] ?? "http://localhost:3000").TrimEnd('/');
            integrationKey = configuration["Crm:IntegrationKey"]?.Trim() ?? string.Empty;
        }

        public bool IsConfigured => !string.IsNullOrWhiteSpace(integrationKey);

        public Task<MirrorResult> UpsertAsync(
            string resource,
            int webId,
            object data,
            CancellationToken cancellationToken = default) =>
            SendAsync(resource, "upsert", webId, null, data, cancellationToken);

        public Task<MirrorResult> UpsertSharedAsync(
            string resource,
            string sharedId,
            object data,
            CancellationToken cancellationToken = default) =>
            SendAsync(resource, "upsert", null, sharedId, data, cancellationToken);

        public Task<MirrorResult> CreateSharedAsync(
            string resource,
            object data,
            CancellationToken cancellationToken = default) =>
            SendAsync(resource, "upsert", null, null, data, cancellationToken);

        public Task<MirrorResult> DeleteAsync(
            string resource,
            int webId,
            string name,
            CancellationToken cancellationToken = default) =>
            SendAsync(resource, "delete", webId, null, new { name }, cancellationToken);

        public Task<MirrorResult> DeleteAsync(
            string resource,
            int webId,
            object data,
            CancellationToken cancellationToken = default) =>
            SendAsync(resource, "delete", webId, null, data, cancellationToken);

        public Task<MirrorResult> DeleteSharedAsync(
            string resource,
            string sharedId,
            object data,
            CancellationToken cancellationToken = default) =>
            SendAsync(resource, "delete", null, sharedId, data, cancellationToken);

        /// <summary>
        /// Grants an admin/moderator app profile to a Firebase account this website just
        /// registered. Routed through the CRM because Firestore's own security rules
        /// refuse a freshly signed-up account writing an elevated role onto itself — this
        /// site holds no Firebase Admin credential to bypass that, and should not. See
        /// app/api/public/web-staff/route.ts on the CRM for the privileged write.
        ///
        /// One attempt, not three: this runs inline while an operator's browser is
        /// waiting on the "create admin" form, so it fails fast rather than holding the
        /// request open through a multi-second retry ladder.
        /// </summary>
        public async Task<MirrorResult> ProvisionStaffAsync(
            string uid,
            string role,
            string name,
            string phone,
            string email,
            CancellationToken cancellationToken = default)
        {
            if (!IsConfigured)
            {
                return MirrorResult.Skipped("Crm:IntegrationKey is not configured");
            }

            try
            {
                var client = httpClientFactory.CreateClient();
                client.Timeout = TimeSpan.FromSeconds(20);

                using var request = new HttpRequestMessage(HttpMethod.Post, $"{baseUrl}/api/public/web-staff")
                {
                    Content = JsonContent.Create(new { uid, role, name, phone, email })
                };
                request.Headers.TryAddWithoutValidation("x-web-integration-key", integrationKey);

                using var response = await client.SendAsync(request, cancellationToken);
                var body = await response.Content.ReadAsStringAsync(cancellationToken);

                if (response.IsSuccessStatusCode)
                {
                    logger.LogInformation("Provisioned staff profile for {Uid} ({Role}) via the CRM", uid, role);
                    return MirrorResult.Ok();
                }

                logger.LogWarning(
                    "Provisioning staff profile for {Uid} returned {Status}: {Body}",
                    uid, (int)response.StatusCode, body);
                return MirrorResult.Failed($"CRM returned {(int)response.StatusCode}");
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Could not provision staff profile for {Uid} via the CRM", uid);
                return MirrorResult.Failed(ex.Message);
            }
        }

        /// <summary>
        /// Read-only list of mobile app accounts (Firestore's `user` collection), for the
        /// "صلاحيات المستخدمين" screen to show alongside the website's own AspNetUsers.
        /// The website uses ASP.NET Identity ids while the app uses Firebase ids, so the
        /// two account stores were never merged — an app-only account was invisible here.
        /// One attempt, not three, same reasoning as ProvisionStaffAsync: this runs while
        /// a page is rendering, so a slow or unreachable CRM should show an empty section
        /// with a warning rather than hold the whole page up on retries.
        /// </summary>
        public async Task<(IReadOnlyList<AppUser> Users, string? Warning)> GetAppUsersAsync(
            CancellationToken cancellationToken = default)
        {
            if (!IsConfigured)
            {
                return (Array.Empty<AppUser>(), "قائمة مستخدمي التطبيق غير متاحة: مفتاح التكامل مع الـ CRM غير مضبوط.");
            }

            try
            {
                var client = httpClientFactory.CreateClient();
                client.Timeout = TimeSpan.FromSeconds(10);

                using var request = new HttpRequestMessage(HttpMethod.Get, $"{baseUrl}/api/public/web-users");
                request.Headers.TryAddWithoutValidation("x-web-integration-key", integrationKey);

                using var response = await client.SendAsync(request, cancellationToken);
                if (!response.IsSuccessStatusCode)
                {
                    var body = await response.Content.ReadAsStringAsync(cancellationToken);
                    logger.LogWarning(
                        "Fetching app users from the CRM returned {Status}: {Body}",
                        (int)response.StatusCode, body);
                    return (Array.Empty<AppUser>(), "تعذر تحميل مستخدمي التطبيق من الـ CRM.");
                }

                var payload = await response.Content.ReadFromJsonAsync<AppUsersEnvelope>(JsonOptions, cancellationToken);
                return ((IReadOnlyList<AppUser>?)payload?.Data ?? Array.Empty<AppUser>(), null);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Could not fetch app users from the CRM");
                return (Array.Empty<AppUser>(), "تعذر الاتصال بالـ CRM لتحميل مستخدمي التطبيق.");
            }
        }

        private sealed record AppUsersEnvelope(List<AppUser> Data);

        private async Task<MirrorResult> SendAsync(
            string resource,
            string operation,
            int? webId,
            string? sharedId,
            object data,
            CancellationToken cancellationToken)
        {
            if (!IsConfigured)
            {
                return MirrorResult.Skipped("Crm:IntegrationKey is not configured");
            }

            Exception? lastException = null;
            for (var attempt = 1; attempt <= 3; attempt++)
            {
                try
                {
                    var client = httpClientFactory.CreateClient();
                    client.Timeout = TimeSpan.FromSeconds(20);

                    using var request = new HttpRequestMessage(HttpMethod.Post, $"{baseUrl}/api/public/web-content")
                    {
                        Content = JsonContent.Create(new { resource, operation, webId, sharedId, data })
                    };
                    request.Headers.TryAddWithoutValidation("x-web-integration-key", integrationKey);

                    using var response = await client.SendAsync(request, cancellationToken);
                    var body = await response.Content.ReadAsStringAsync(cancellationToken);

                    if (response.IsSuccessStatusCode)
                    {
                        logger.LogInformation(
                            "Mirrored {Operation} of {Resource} #{WebId} to the CRM on attempt {Attempt}",
                            operation, resource, webId, attempt);
                        catalog.InvalidateCatalog();
                        return MirrorResult.Ok();
                    }

                    // Validation, authorization and conflicts will not be healed by a retry.
                    if ((int)response.StatusCode < 500 && response.StatusCode != System.Net.HttpStatusCode.RequestTimeout)
                    {
                        logger.LogWarning(
                            "Mirroring {Operation} of {Resource} #{WebId} to the CRM returned {Status}: {Body}",
                            operation, resource, webId, (int)response.StatusCode, body);
                        return MirrorResult.Failed($"CRM returned {(int)response.StatusCode}");
                    }

                    lastException = new HttpRequestException(
                        $"CRM returned {(int)response.StatusCode}: {body}");
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    lastException = ex;
                }

                if (attempt < 3)
                {
                    await Task.Delay(TimeSpan.FromMilliseconds(250 * attempt), cancellationToken);
                }
            }

            // Never rethrow: the local change already succeeded, and an unreachable
            // CRM must not turn a completed save into an error page.
            logger.LogWarning(
                lastException,
                "Could not mirror {Operation} of {Resource} #{WebId} to the CRM after retries",
                operation, resource, webId);
            return MirrorResult.Failed(lastException?.Message ?? "CRM is unavailable");
        }
    }

    /// <summary>Mirrors lib/customer-data.ts's normalizeCustomer shape on the CRM.</summary>
    public sealed record AppUser(
        string Id,
        string Name,
        string Phone,
        string Email,
        bool IsActive,
        bool IsPhoneBlocked,
        string Role);

    public sealed record MirrorResult(bool Succeeded, bool WasSkipped, string? Reason)
    {
        public static MirrorResult Ok() => new(true, false, null);
        public static MirrorResult Skipped(string reason) => new(false, true, reason);
        public static MirrorResult Failed(string reason) => new(false, false, reason);

        /// <summary>Message to surface to the operator, or null when everything published.</summary>
        public string? Warning => Succeeded
            ? null
            : WasSkipped
                ? "تم الحفظ محليًا. مشاركة التعديل مع التطبيق والـ CRM غير مفعّلة (مفتاح التكامل غير مضبوط)."
                : "تم الحفظ محليًا، لكن تعذّر إرسال التعديل إلى الـ CRM والتطبيق. سيلزم إعادة الحفظ لاحقًا.";
    }
}
