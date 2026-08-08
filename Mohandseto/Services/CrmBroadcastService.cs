using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace Mohandseto.Services
{
    public sealed class CrmBroadcastService
    {
        private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };
        private readonly IHttpClientFactory httpClientFactory;
        private readonly ILogger<CrmBroadcastService> logger;
        private readonly string baseUrl;
        private readonly string integrationKey;

        public CrmBroadcastService(IHttpClientFactory httpClientFactory, IConfiguration configuration, ILogger<CrmBroadcastService> logger)
        {
            this.httpClientFactory = httpClientFactory;
            this.logger = logger;
            baseUrl = (configuration["Crm:BaseUrl"] ?? "http://localhost:3000").TrimEnd('/');
            integrationKey = configuration["Crm:IntegrationKey"]?.Trim() ?? string.Empty;
        }

        public async Task<(List<CrmBroadcast> Items, string? Warning)> GetAsync(CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(integrationKey)) return (new(), "مفتاح التكامل مع CRM غير مضبوط.");
            try
            {
                using var request = Request(HttpMethod.Get, "/api/public/web-broadcasts");
                using var response = await httpClientFactory.CreateClient("Crm").SendAsync(request, cancellationToken);
                if (!response.IsSuccessStatusCode) return (new(), $"تعذر تحميل الإعلانات من CRM ({(int)response.StatusCode}).");
                var envelope = await response.Content.ReadFromJsonAsync<CrmBroadcastEnvelope>(JsonOptions, cancellationToken);
                return (envelope?.Data ?? new(), null);
            }
            catch (Exception exception)
            {
                logger.LogWarning(exception, "Unable to load shared broadcasts");
                return (new(), "تعذر الاتصال بـCRM لتحميل الإعلانات.");
            }
        }

        public async Task<MirrorResult> SaveAsync(string? sharedId, object data, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(integrationKey)) return MirrorResult.Skipped("Crm:IntegrationKey is not configured");
            try
            {
                using var request = Request(HttpMethod.Post, "/api/public/web-broadcasts");
                request.Content = JsonContent.Create(new { operation = "upsert", sharedId, data });
                using var response = await httpClientFactory.CreateClient("Crm").SendAsync(request, cancellationToken);
                if (response.IsSuccessStatusCode) return MirrorResult.Ok();
                var body = await response.Content.ReadAsStringAsync(cancellationToken);
                logger.LogWarning("Saving shared broadcast returned {Status}: {Body}", (int)response.StatusCode, body);
                return MirrorResult.Failed($"CRM returned {(int)response.StatusCode}");
            }
            catch (Exception exception)
            {
                logger.LogWarning(exception, "Unable to save shared broadcast");
                return MirrorResult.Failed(exception.Message);
            }
        }

        public async Task<MirrorResult> DeleteAsync(string sharedId, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(integrationKey)) return MirrorResult.Skipped("Crm:IntegrationKey is not configured");
            try
            {
                using var request = Request(HttpMethod.Post, "/api/public/web-broadcasts");
                request.Content = JsonContent.Create(new { operation = "delete", sharedId, data = new { } });
                using var response = await httpClientFactory.CreateClient("Crm").SendAsync(request, cancellationToken);
                return response.IsSuccessStatusCode ? MirrorResult.Ok() : MirrorResult.Failed($"CRM returned {(int)response.StatusCode}");
            }
            catch (Exception exception)
            {
                logger.LogWarning(exception, "Unable to delete shared broadcast {SharedId}", sharedId);
                return MirrorResult.Failed(exception.Message);
            }
        }

        public async Task<(CrmBroadcastMedia? Media, string? Error)> UploadAsync(IFormFile file, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(integrationKey)) return (null, "مفتاح التكامل مع CRM غير مضبوط.");
            if (file.Length <= 0) return (null, "الملف فارغ.");
            if (file.Length > 8 * 1024 * 1024) return (null, $"الملف {file.FileName} أكبر من حد الرفع المباشر 8MB.");
            var type = file.ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase) ? "image"
                : file.ContentType.StartsWith("video/", StringComparison.OrdinalIgnoreCase) ? "video" : null;
            if (type is null) return (null, $"نوع الملف {file.FileName} غير مدعوم.");
            try
            {
                using var client = httpClientFactory.CreateClient();
                client.Timeout = TimeSpan.FromMinutes(3);
                using var request = Request(HttpMethod.Post, "/api/uploads");
                using var form = new MultipartFormDataContent();
                using var stream = file.OpenReadStream();
                using var content = new StreamContent(stream);
                content.Headers.ContentType = MediaTypeHeaderValue.Parse(file.ContentType);
                form.Add(content, "file", file.FileName);
                form.Add(new StringContent("broadcasts/web"), "folder");
                request.Content = form;
                using var response = await client.SendAsync(request, cancellationToken);
                var body = await response.Content.ReadAsStringAsync(cancellationToken);
                if (!response.IsSuccessStatusCode) return (null, $"تعذر رفع {file.FileName}: {body}");
                var envelope = JsonSerializer.Deserialize<UploadEnvelope>(body, JsonOptions);
                return string.IsNullOrWhiteSpace(envelope?.Data?.Url)
                    ? (null, $"لم يرجع CRM رابطًا للملف {file.FileName}.")
                    : (new CrmBroadcastMedia { Url = envelope.Data.Url, Name = file.FileName, Type = type, SizeBytes = file.Length }, null);
            }
            catch (Exception exception)
            {
                logger.LogWarning(exception, "Unable to upload broadcast media {FileName}", file.FileName);
                return (null, $"تعذر رفع {file.FileName}.");
            }
        }

        private HttpRequestMessage Request(HttpMethod method, string path)
        {
            var request = new HttpRequestMessage(method, $"{baseUrl}{path}");
            request.Headers.TryAddWithoutValidation("x-web-integration-key", integrationKey);
            return request;
        }

        private sealed record CrmBroadcastEnvelope(List<CrmBroadcast> Data);
        private sealed record UploadEnvelope(UploadData Data);
        private sealed record UploadData(string Url, string Name, string Path);
    }

    public sealed class CrmBroadcast
    {
        public string Id { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Body { get; set; } = string.Empty;
        public string TargetAudience { get; set; } = "all";
        public string RecipientUserId { get; set; } = string.Empty;
        public string Route { get; set; } = string.Empty;
        public List<CrmBroadcastMedia> Media { get; set; } = new();
        public string CreatedAt { get; set; } = string.Empty;
    }

    public sealed class CrmBroadcastMedia
    {
        public string Url { get; set; } = string.Empty;
        public string Type { get; set; } = "image";
        public string Name { get; set; } = string.Empty;
        public long SizeBytes { get; set; }
    }
}
