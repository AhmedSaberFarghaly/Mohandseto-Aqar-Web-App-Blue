using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Mohandseto.Services
{
    /// <summary>
    /// Uses the same Firebase Authentication tenant and the same `user/{uid}` profile
    /// collection as the mobile application. ASP.NET Identity remains the website's
    /// cookie/profile store; it is not the password authority for shared accounts.
    /// </summary>
    public sealed class FirebaseCustomerAuthService
    {
        public const string LoginProvider = "Firebase";

        private readonly IHttpClientFactory httpClientFactory;
        private readonly ILogger<FirebaseCustomerAuthService> logger;
        private readonly string apiKey;
        private readonly string projectId;

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

        public FirebaseCustomerAuthService(
            IHttpClientFactory httpClientFactory,
            IConfiguration configuration,
            ILogger<FirebaseCustomerAuthService> logger)
        {
            this.httpClientFactory = httpClientFactory;
            this.logger = logger;
            apiKey = (configuration["Firebase:ApiKey"]
                ?? configuration["FIREBASE_WEB_API_KEY"]
                ?? configuration["NEXT_PUBLIC_FIREBASE_API_KEY"]
                ?? string.Empty).Trim();
            projectId = (configuration["Firebase:ProjectId"]
                ?? configuration["FIREBASE_PROJECT_ID"]
                ?? configuration["NEXT_PUBLIC_FIREBASE_PROJECT_ID"]
                ?? string.Empty).Trim();
        }

        public bool IsConfigured =>
            !string.IsNullOrWhiteSpace(apiKey) &&
            !string.IsNullOrWhiteSpace(projectId);

        public async Task<FirebaseAuthResult> LoginAsync(
            string email,
            string password,
            CancellationToken cancellationToken = default)
        {
            if (!IsConfigured)
            {
                return FirebaseAuthResult.Failed(FirebaseAuthError.NotConfigured);
            }

            var authResult = await SendAuthRequestAsync(
                "accounts:signInWithPassword",
                new { email = email.Trim(), password, returnSecureToken = true },
                cancellationToken);

            if (!authResult.Succeeded || authResult.Customer is null)
            {
                return authResult;
            }

            var profile = await LoadProfileAsync(
                authResult.Customer.Uid,
                authResult.IdToken!,
                cancellationToken);

            return authResult with
            {
                Customer = authResult.Customer with
                {
                    Name = profile?.Name ?? authResult.Customer.Name,
                    Phone = profile?.Phone ?? authResult.Customer.Phone,
                    Address = profile?.Address ?? authResult.Customer.Address,
                    Role = profile?.Role ?? authResult.Customer.Role,
                    IsActive = profile?.IsActive ?? true,
                    IsPhoneBlocked = profile?.IsPhoneBlocked ?? false,
                    // No profile document means no grants — never fall back to something
                    // permissive when the authority for this account could not be read.
                    Permissions = profile?.Permissions ?? AppPermissions.Empty()
                }
            };
        }

        public async Task<FirebaseAuthResult> RegisterAsync(
            string email,
            string password,
            string name,
            string phone,
            string address,
            CancellationToken cancellationToken = default)
        {
            if (!IsConfigured)
            {
                return FirebaseAuthResult.Failed(FirebaseAuthError.NotConfigured);
            }

            var authResult = await SendAuthRequestAsync(
                "accounts:signUp",
                new
                {
                    email = email.Trim(),
                    password,
                    returnSecureToken = true
                },
                cancellationToken);

            if (!authResult.Succeeded || authResult.Customer is null)
            {
                return authResult;
            }

            var customer = authResult.Customer with
            {
                Name = name.Trim(),
                Phone = phone.Trim(),
                Address = address.Trim(),
                IsActive = true,
                IsPhoneBlocked = false
            };

            if (!await SaveProfileAsync(customer, authResult.IdToken!, cancellationToken))
            {
                await DeleteNewFirebaseAccountAsync(authResult.IdToken!, cancellationToken);
                return FirebaseAuthResult.Failed(FirebaseAuthError.ProfileWriteFailed);
            }

            return authResult with { Customer = customer };
        }

        /// <summary>
        /// Registers a Firebase Auth account without writing any Firestore profile.
        ///
        /// Used when the caller intends to grant an elevated role: Firestore's security
        /// rules refuse a freshly signed-up account writing role/permissions onto itself
        /// with its own ID token — correctly, since allowing that would let anyone grant
        /// themselves admin at signup. Elevating this account is done afterwards by the
        /// CRM, over its own server-to-server channel, which has the credential to write
        /// past those rules. See CrmContentMirror.ProvisionStaffAsync.
        /// </summary>
        public async Task<(bool Succeeded, string? Uid, FirebaseAuthError Error)> CreateAccountOnlyAsync(
            string email,
            string password,
            CancellationToken cancellationToken = default)
        {
            if (!IsConfigured)
            {
                return (false, null, FirebaseAuthError.NotConfigured);
            }

            var authResult = await SendAuthRequestAsync(
                "accounts:signUp",
                new { email = email.Trim(), password, returnSecureToken = true },
                cancellationToken);

            return authResult.Succeeded && authResult.Customer is not null
                ? (true, authResult.Customer.Uid, FirebaseAuthError.None)
                : (false, null, authResult.Error);
        }

        public async Task<bool> SendPasswordResetEmailAsync(
            string email,
            CancellationToken cancellationToken = default)
        {
            if (!IsConfigured || string.IsNullOrWhiteSpace(email))
            {
                return false;
            }

            try
            {
                var client = CreateClient();
                using var response = await client.PostAsJsonAsync(
                    $"https://identitytoolkit.googleapis.com/v1/accounts:sendOobCode?key={Uri.EscapeDataString(apiKey)}",
                    new { requestType = "PASSWORD_RESET", email = email.Trim() },
                    JsonOptions,
                    cancellationToken);
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Firebase password-reset request failed");
                return false;
            }
        }

        private async Task<FirebaseAuthResult> SendAuthRequestAsync(
            string operation,
            object payload,
            CancellationToken cancellationToken)
        {
            try
            {
                var client = CreateClient();
                using var response = await client.PostAsJsonAsync(
                    $"https://identitytoolkit.googleapis.com/v1/{operation}?key={Uri.EscapeDataString(apiKey)}",
                    payload,
                    JsonOptions,
                    cancellationToken);

                var body = await response.Content.ReadAsStringAsync(cancellationToken);
                if (!response.IsSuccessStatusCode)
                {
                    return FirebaseAuthResult.Failed(MapError(body));
                }

                var value = JsonSerializer.Deserialize<FirebaseIdentityResponse>(body, JsonOptions);
                if (value is null ||
                    string.IsNullOrWhiteSpace(value.LocalId) ||
                    string.IsNullOrWhiteSpace(value.IdToken))
                {
                    return FirebaseAuthResult.Failed(FirebaseAuthError.Unavailable);
                }

                return new FirebaseAuthResult(
                    true,
                    FirebaseAuthError.None,
                    new FirebaseCustomer(
                        value.LocalId,
                        value.Email ?? string.Empty,
                        value.DisplayName ?? string.Empty,
                        string.Empty,
                        string.Empty,
                        "user",
                        true,
                        false),
                    value.IdToken);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Firebase Authentication request {Operation} failed", operation);
                return FirebaseAuthResult.Failed(FirebaseAuthError.Unavailable);
            }
        }

        private async Task<FirebaseCustomer?> LoadProfileAsync(
            string uid,
            string idToken,
            CancellationToken cancellationToken)
        {
            try
            {
                var client = CreateClient(idToken);
                using var response = await client.GetAsync(
                    FirestoreDocumentUrl(uid),
                    cancellationToken);
                if (response.StatusCode == HttpStatusCode.NotFound)
                {
                    return null;
                }

                response.EnsureSuccessStatusCode();
                var document = await response.Content.ReadFromJsonAsync<FirestoreDocument>(
                    JsonOptions,
                    cancellationToken);
                var fields = document?.Fields;
                if (fields is null)
                {
                    return null;
                }

                return new FirebaseCustomer(
                    uid,
                    ReadString(fields, "email"),
                    ReadString(fields, "name"),
                    ReadString(fields, "phone"),
                    ReadString(fields, "address"),
                    ReadString(fields, "role"),
                    ReadBool(fields, "isActive", true),
                    ReadBool(fields, "isPhoneBlocked", false),
                    ReadPermissions(fields));
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Could not load Firebase customer profile {Uid}", uid);
                return null;
            }
        }

        private async Task<bool> SaveProfileAsync(
            FirebaseCustomer customer,
            string idToken,
            CancellationToken cancellationToken)
        {
            try
            {
                var fields = new Dictionary<string, object>
                {
                    ["name"] = StringField(customer.Name),
                    ["phone"] = StringField(customer.Phone),
                    ["email"] = StringField(customer.Email),
                    ["address"] = StringField(customer.Address),
                    ["imageUrl"] = StringField(string.Empty),
                    ["role"] = StringField("user"),
                    ["permissions"] = new { mapValue = new { fields = new Dictionary<string, object>() } },
                    ["isActive"] = BoolField(true),
                    ["isPhoneBlocked"] = BoolField(false),
                    ["requiresEmailVerification"] = BoolField(false)
                };

                var client = CreateClient(idToken);
                using var response = await client.PatchAsJsonAsync(
                    FirestoreDocumentUrl(customer.Uid),
                    new { fields },
                    JsonOptions,
                    cancellationToken);

                if (response.IsSuccessStatusCode)
                {
                    return true;
                }

                logger.LogWarning(
                    "Firebase customer profile write returned {Status}",
                    (int)response.StatusCode);
                return false;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Could not create Firebase customer profile");
                return false;
            }
        }

        private async Task DeleteNewFirebaseAccountAsync(
            string idToken,
            CancellationToken cancellationToken)
        {
            try
            {
                var client = CreateClient();
                await client.PostAsJsonAsync(
                    $"https://identitytoolkit.googleapis.com/v1/accounts:delete?key={Uri.EscapeDataString(apiKey)}",
                    new { idToken },
                    JsonOptions,
                    cancellationToken);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Could not roll back an incomplete Firebase registration");
            }
        }

        private HttpClient CreateClient(string? idToken = null)
        {
            var client = httpClientFactory.CreateClient();
            client.Timeout = TimeSpan.FromSeconds(20);
            if (!string.IsNullOrWhiteSpace(idToken))
            {
                client.DefaultRequestHeaders.Authorization =
                    new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", idToken);
            }
            return client;
        }

        private string FirestoreDocumentUrl(string uid) =>
            $"https://firestore.googleapis.com/v1/projects/{Uri.EscapeDataString(projectId)}/databases/(default)/documents/user/{Uri.EscapeDataString(uid)}";

        private static object StringField(string value) => new { stringValue = value ?? string.Empty };
        private static object BoolField(bool value) => new { booleanValue = value };

        private static string ReadString(
            IReadOnlyDictionary<string, FirestoreValue> fields,
            string name) =>
            fields.TryGetValue(name, out var value) ? value.StringValue ?? string.Empty : string.Empty;

        private static bool ReadBool(
            IReadOnlyDictionary<string, FirestoreValue> fields,
            string name,
            bool fallback) =>
            fields.TryGetValue(name, out var value) ? value.BooleanValue ?? fallback : fallback;

        /// <summary>
        /// Reads the permission grid the CRM writes onto the customer. Normalising through
        /// AppPermissions means a module the app adds but this site does not know about is
        /// dropped rather than half-honoured, and anything absent reads as not granted.
        /// </summary>
        private static Dictionary<string, Dictionary<string, bool>> ReadPermissions(
            IReadOnlyDictionary<string, FirestoreValue> fields)
        {
            if (!fields.TryGetValue("permissions", out var value) || value.MapValue?.Fields is null)
            {
                return AppPermissions.Empty();
            }

            var parsed = new Dictionary<string, Dictionary<string, bool>>();
            foreach (var (module, moduleValue) in value.MapValue.Fields)
            {
                if (moduleValue.MapValue?.Fields is null) continue;
                var row = new Dictionary<string, bool>();
                foreach (var (action, actionValue) in moduleValue.MapValue.Fields)
                {
                    row[action] = actionValue.BooleanValue ?? false;
                }

                parsed[module] = row;
            }

            return AppPermissions.Normalize(parsed);
        }

        private static FirebaseAuthError MapError(string body)
        {
            string message = string.Empty;
            try
            {
                message = JsonSerializer.Deserialize<FirebaseErrorEnvelope>(body, JsonOptions)
                    ?.Error?.Message ?? string.Empty;
            }
            catch
            {
                // Keep a stable result even if an upstream proxy returns non-JSON.
            }

            if (message.StartsWith("EMAIL_EXISTS", StringComparison.OrdinalIgnoreCase))
                return FirebaseAuthError.EmailExists;
            if (message.StartsWith("WEAK_PASSWORD", StringComparison.OrdinalIgnoreCase))
                return FirebaseAuthError.WeakPassword;
            if (message.StartsWith("USER_DISABLED", StringComparison.OrdinalIgnoreCase))
                return FirebaseAuthError.Disabled;
            if (message.StartsWith("EMAIL_NOT_FOUND", StringComparison.OrdinalIgnoreCase) ||
                message.StartsWith("INVALID_PASSWORD", StringComparison.OrdinalIgnoreCase) ||
                message.StartsWith("INVALID_LOGIN_CREDENTIALS", StringComparison.OrdinalIgnoreCase))
                return FirebaseAuthError.InvalidCredentials;
            return FirebaseAuthError.Unavailable;
        }

        private sealed record FirebaseIdentityResponse(
            string? LocalId,
            string? Email,
            string? DisplayName,
            string? IdToken);

        private sealed record FirebaseErrorEnvelope(FirebaseErrorBody? Error);
        private sealed record FirebaseErrorBody(string? Message);
        private sealed record FirestoreDocument(Dictionary<string, FirestoreValue>? Fields);

        // MapValue exists so `permissions` can be read. Firestore nests it two levels:
        // mapValue.fields.<module>.mapValue.fields.<action>.booleanValue
        private sealed record FirestoreValue(
            string? StringValue,
            bool? BooleanValue,
            FirestoreMap? MapValue);

        private sealed record FirestoreMap(Dictionary<string, FirestoreValue>? Fields);
    }

    public sealed record FirebaseCustomer(
        string Uid,
        string Email,
        string Name,
        string Phone,
        string Address,
        string Role,
        bool IsActive,
        bool IsPhoneBlocked,
        Dictionary<string, Dictionary<string, bool>>? Permissions = null);

    public sealed record FirebaseAuthResult(
        bool Succeeded,
        FirebaseAuthError Error,
        FirebaseCustomer? Customer,
        string? IdToken)
    {
        public static FirebaseAuthResult Failed(FirebaseAuthError error) =>
            new(false, error, null, null);
    }

    public enum FirebaseAuthError
    {
        None,
        NotConfigured,
        InvalidCredentials,
        EmailExists,
        WeakPassword,
        Disabled,
        ProfileWriteFailed,
        Unavailable
    }
}
