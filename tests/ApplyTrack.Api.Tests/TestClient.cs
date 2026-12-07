using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using ApplyTrack.Api.Contracts;
using ApplyTrack.Domain.Enums;

namespace ApplyTrack.Api.Tests;

internal static class TestClient
{
    public const string DefaultPassword = "Password123";

    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public static async Task<AuthResponse> RegisterAsync(
        this HttpClient client,
        string? email = null,
        string password = DefaultPassword)
    {
        email ??= $"user-{Guid.NewGuid():N}@example.com";

        var response = await client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest { Email = email, Password = password },
            Json);

        response.EnsureSuccessStatusCode();
        var auth = await response.Content.ReadFromJsonAsync<AuthResponse>(Json);
        return auth ?? throw new InvalidOperationException("The register endpoint returned no body.");
    }

    public static async Task<HttpClient> CreateSignedInClientAsync(this ApiFactory factory)
    {
        var client = factory.CreateClient();
        var auth = await client.RegisterAsync();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.Token);
        return client;
    }

    public static Task<HttpResponseMessage> PostApplicationAsync(this HttpClient client, ApplicationRequest request) =>
        client.PostAsJsonAsync("/api/applications", request, Json);

    public static async Task<ApplicationResponse> CreateApplicationAsync(this HttpClient client, ApplicationRequest request)
    {
        var response = await client.PostApplicationAsync(request);
        response.EnsureSuccessStatusCode();
        var created = await response.Content.ReadFromJsonAsync<ApplicationResponse>(Json);
        return created ?? throw new InvalidOperationException("The create endpoint returned no body.");
    }

    public static Task<HttpResponseMessage> PutApplicationAsync(this HttpClient client, Guid id, ApplicationRequest request) =>
        client.PutAsJsonAsync($"/api/applications/{id}", request, Json);

    public static async Task<PagedResponse<ApplicationResponse>> ListApplicationsAsync(this HttpClient client, string query = "")
    {
        var response = await client.GetAsync($"/api/applications{query}");
        response.EnsureSuccessStatusCode();
        var page = await response.Content.ReadFromJsonAsync<PagedResponse<ApplicationResponse>>(Json);
        return page ?? throw new InvalidOperationException("The list endpoint returned no body.");
    }

    public static async Task<ApplicationStatsResponse> GetStatsAsync(this HttpClient client)
    {
        var response = await client.GetAsync("/api/applications/stats");
        response.EnsureSuccessStatusCode();
        var stats = await response.Content.ReadFromJsonAsync<ApplicationStatsResponse>(Json);
        return stats ?? throw new InvalidOperationException("The stats endpoint returned no body.");
    }

    public static ApplicationRequest SampleApplication(
        string company = "Acme",
        ApplicationStatus status = ApplicationStatus.Applied,
        DateOnly? appliedDate = null) => new()
    {
        Company = company,
        RoleTitle = ".NET Backend Developer",
        JobLink = "https://example.com/jobs/42",
        Source = "LinkedIn",
        Status = status,
        AppliedDate = appliedDate,
        Notes = "Referred by a friend"
    };

    public static InterviewRequest SampleInterview(DateTimeOffset? scheduledAt = null, InterviewType type = InterviewType.Video) => new()
    {
        ScheduledAt = scheduledAt ?? DateTimeOffset.UtcNow.AddDays(3),
        Type = type,
        Notes = "Technical round with the backend team"
    };
}
