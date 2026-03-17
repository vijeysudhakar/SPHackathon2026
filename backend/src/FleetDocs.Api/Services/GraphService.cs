using System.Net.Http.Headers;
using System.Text.Json;
using Azure.Core;
using Azure.Identity;
using Microsoft.Graph;
using Microsoft.Graph.Models;

namespace FleetDocs.Api.Services;

public interface IGraphService
{
    Task<string> CreateContainerAsync(string displayName);
    Task<string> UploadDocumentAsync(string containerId, string fileName, Stream content);
    Task<Stream> DownloadDocumentAsync(string containerId, string itemId);
    Task DeleteDocumentAsync(string containerId, string itemId);
}

public class GraphService : IGraphService
{
    private const string GraphBaseUrl = "https://graph.microsoft.com/v1.0";
    private readonly GraphServiceClient? _graphClient;
    private readonly ClientSecretCredential? _credential;
    private readonly IConfiguration _configuration;
    private readonly ILogger<GraphService> _logger;
    private readonly bool _isConfigured;
    private readonly string? _fixedContainerId;

    public GraphService(IConfiguration configuration, ILogger<GraphService> logger)
    {
        _configuration = configuration;
        _logger = logger;

        _fixedContainerId = _configuration["SharePointEmbedded:ContainerId"];

        var tenantId = _configuration["AzureAd:TenantId"];
        var clientId = _configuration["AzureAd:ClientId"];
        var clientSecret = _configuration["AzureAd:ClientSecret"];

        if (!string.IsNullOrEmpty(tenantId) && tenantId != "YOUR_TENANT_ID" &&
            !string.IsNullOrEmpty(clientId) && clientId != "YOUR_CLIENT_ID" &&
            !string.IsNullOrEmpty(clientSecret) && clientSecret != "YOUR_CLIENT_SECRET")
        {
            _credential = new ClientSecretCredential(tenantId, clientId, clientSecret);
            _graphClient = new GraphServiceClient(_credential, new[] { "https://graph.microsoft.com/.default" });
            _isConfigured = true;
            _logger.LogInformation("Graph API client initialized successfully");
        }
        else
        {
            _credential = null;
            _isConfigured = false;
            _logger.LogWarning("Graph API is not configured — using mock responses for demo");
        }
    }

    /// <summary>True if containerId looks like a real SharePoint Embedded container (e.g. b!xxx).</summary>
    private static bool IsRealContainerId(string containerId) =>
        !string.IsNullOrEmpty(containerId) &&
        containerId.StartsWith("b!", StringComparison.OrdinalIgnoreCase);

    public async Task<string> CreateContainerAsync(string displayName)
    {
        // Single-tenant / pre-provisioned mode: reuse an existing container instead of creating per-customer.
        if (!string.IsNullOrWhiteSpace(_fixedContainerId))
        {
            _logger.LogInformation("Using pre-configured SharePoint Embedded container {ContainerId} for customer {DisplayName}", _fixedContainerId, displayName);
            return _fixedContainerId;
        }

        if (!_isConfigured || _graphClient is null)
        {
            var mockId = $"mock-container-{Guid.NewGuid():N}";
            _logger.LogWarning("Graph not configured. Returning mock container ID: {ContainerId}", mockId);
            return mockId;
        }

        var containerTypeId = _configuration["SharePointEmbedded:ContainerTypeId"] ?? string.Empty;

        var container = new FileStorageContainer
        {
            DisplayName = displayName,
            ContainerTypeId = Guid.Parse(containerTypeId),
            Description = $"FleetDocs container for {displayName}"
        };

        var result = await _graphClient.Storage.FileStorage.Containers.PostAsync(container);
        var containerId = result?.Id ?? throw new InvalidOperationException("Failed to create SharePoint container");

        try
        {
            var token = await GetAccessTokenAsync();
            var activateUrl = $"{GraphBaseUrl}/storage/fileStorage/containers/{containerId}/activate";
            using var activateRequest = new HttpRequestMessage(HttpMethod.Post, activateUrl);
            activateRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            using var httpClient = new HttpClient();
            var activateResponse = await httpClient.SendAsync(activateRequest);
            if (activateResponse.IsSuccessStatusCode)
                _logger.LogInformation("Activated SharePoint container {ContainerId}", containerId);
            else
                _logger.LogWarning("Container activate returned {StatusCode} (upload may still activate it)", activateResponse.StatusCode);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Container activate failed (upload may still activate it): {ContainerId}", containerId);
        }

        _logger.LogInformation("Created SharePoint container {ContainerId} for {DisplayName}", containerId, displayName);
        return containerId;
    }

    public async Task<string> UploadDocumentAsync(string containerId, string fileName, Stream content)
    {
        if (!_isConfigured || _graphClient is null)
        {
            var mockItemId = $"mock-item-{Guid.NewGuid():N}";
            _logger.LogWarning("Graph not configured. Returning mock item ID: {ItemId}", mockItemId);
            return mockItemId;
        }

        if (!IsRealContainerId(containerId))
        {
            throw new InvalidOperationException(
                "This customer's container was created with demo data. Create a new customer from the app to upload files to SharePoint Embedded.");
        }

        var token = await GetAccessTokenAsync();
        var escapedName = Uri.EscapeDataString(fileName);
        var url = $"{GraphBaseUrl}/drives/{containerId}/root:/{escapedName}:/content";

        using var request = new HttpRequestMessage(HttpMethod.Put, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Content = new StreamContent(content);
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");

        using var client = new HttpClient();
        var response = await client.SendAsync(request);

        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync();
            _logger.LogError("Graph upload failed {StatusCode}: {Body}", response.StatusCode, body);
            throw new InvalidOperationException($"Failed to upload to SharePoint Embedded: {response.StatusCode}. {body}");
        }

        var json = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(json);
        var itemId = doc.RootElement.GetProperty("id").GetString() ?? throw new InvalidOperationException("No id in response");

        _logger.LogInformation("Uploaded {FileName} to container {ContainerId}, item {ItemId}", fileName, containerId, itemId);
        return itemId;
    }

    public async Task<Stream> DownloadDocumentAsync(string containerId, string itemId)
    {
        if (!_isConfigured || _graphClient is null)
        {
            _logger.LogWarning("Graph not configured. Returning empty stream for mock download");
            return new MemoryStream();
        }

        if (!IsRealContainerId(containerId))
            return new MemoryStream();

        var token = await GetAccessTokenAsync();
        var url = $"{GraphBaseUrl}/drives/{containerId}/items/{itemId}/content";

        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var client = new HttpClient();
        var response = await client.SendAsync(request);
        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning("Graph download failed {StatusCode} for item {ItemId}", response.StatusCode, itemId);
            return new MemoryStream();
        }

        var stream = new MemoryStream();
        await response.Content.CopyToAsync(stream);
        stream.Position = 0;
        return stream;
    }

    public async Task DeleteDocumentAsync(string containerId, string itemId)
    {
        if (!_isConfigured || _graphClient is null)
        {
            _logger.LogWarning("Graph not configured. Skipping mock delete for item {ItemId}", itemId);
            return;
        }

        if (!IsRealContainerId(containerId))
            return;

        var token = await GetAccessTokenAsync();
        var url = $"{GraphBaseUrl}/drives/{containerId}/items/{itemId}";

        using var request = new HttpRequestMessage(HttpMethod.Delete, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var client = new HttpClient();
        await client.SendAsync(request);
        _logger.LogInformation("Deleted item {ItemId} from container {ContainerId}", itemId, containerId);
    }

    private async Task<string> GetAccessTokenAsync()
    {
        if (_credential is null)
            throw new InvalidOperationException("Graph credential not configured");
        var context = new TokenRequestContext(new[] { "https://graph.microsoft.com/.default" });
        var token = await _credential.GetTokenAsync(context);
        return token.Token;
    }
}
