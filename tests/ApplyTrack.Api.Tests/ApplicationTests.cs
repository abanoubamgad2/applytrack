using System.Net;
using System.Net.Http.Json;
using ApplyTrack.Api.Contracts;
using ApplyTrack.Domain.Enums;

namespace ApplyTrack.Api.Tests;

public sealed class ApplicationTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Create_stores_the_application_and_returns_it()
    {
        var client = await factory.CreateSignedInClientAsync();

        var created = await client.CreateApplicationAsync(TestClient.SampleApplication("Vodafone"));

        Assert.NotEqual(Guid.Empty, created.Id);
        Assert.Equal("Vodafone", created.Company);
        Assert.Equal(ApplicationStatus.Applied, created.Status);
        Assert.Equal(".NET Backend Developer", created.RoleTitle);
        Assert.Equal(DateOnly.FromDateTime(DateTime.UtcNow), created.AppliedDate);
    }

    [Fact]
    public async Task Get_by_id_returns_the_stored_application()
    {
        var client = await factory.CreateSignedInClientAsync();
        var created = await client.CreateApplicationAsync(TestClient.SampleApplication("Instabug"));

        var response = await client.GetAsync($"/api/applications/{created.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var fetched = await response.Content.ReadFromJsonAsync<ApplicationResponse>(TestClient.Json);
        Assert.Equal(created.Id, fetched!.Id);
        Assert.Equal("Instabug", fetched.Company);
    }

    [Fact]
    public async Task Update_replaces_the_editable_fields()
    {
        var client = await factory.CreateSignedInClientAsync();
        var created = await client.CreateApplicationAsync(TestClient.SampleApplication("Old Company"));

        var update = TestClient.SampleApplication("New Company", ApplicationStatus.Interview);
        update.RoleTitle = "Senior .NET Developer";
        update.Notes = "Second round scheduled";

        var response = await client.PutApplicationAsync(created.Id, update);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = await response.Content.ReadFromJsonAsync<ApplicationResponse>(TestClient.Json);
        Assert.Equal("New Company", updated!.Company);
        Assert.Equal("Senior .NET Developer", updated.RoleTitle);
        Assert.Equal(ApplicationStatus.Interview, updated.Status);
        Assert.Equal("Second round scheduled", updated.Notes);
    }

    [Fact]
    public async Task Delete_removes_the_application()
    {
        var client = await factory.CreateSignedInClientAsync();
        var created = await client.CreateApplicationAsync(TestClient.SampleApplication());

        var deleteResponse = await client.DeleteAsync($"/api/applications/{created.Id}");
        var getResponse = await client.GetAsync($"/api/applications/{created.Id}");

        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, getResponse.StatusCode);
    }

    [Fact]
    public async Task List_filters_by_status()
    {
        var client = await factory.CreateSignedInClientAsync();
        await client.CreateApplicationAsync(TestClient.SampleApplication("Applied Co", ApplicationStatus.Applied));
        await client.CreateApplicationAsync(TestClient.SampleApplication("Interview Co", ApplicationStatus.Interview));
        await client.CreateApplicationAsync(TestClient.SampleApplication("Rejected Co", ApplicationStatus.Rejected));

        var page = await client.ListApplicationsAsync("?status=Interview");

        Assert.Equal(1, page.TotalCount);
        Assert.Single(page.Items);
        Assert.Equal("Interview Co", page.Items[0].Company);
        Assert.Equal(ApplicationStatus.Interview, page.Items[0].Status);
    }

    [Fact]
    public async Task List_filters_by_applied_date_range()
    {
        var client = await factory.CreateSignedInClientAsync();
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        await client.CreateApplicationAsync(TestClient.SampleApplication("Old", appliedDate: today.AddDays(-30)));
        await client.CreateApplicationAsync(TestClient.SampleApplication("Middle", appliedDate: today.AddDays(-10)));
        await client.CreateApplicationAsync(TestClient.SampleApplication("Recent", appliedDate: today.AddDays(-1)));

        var from = today.AddDays(-15).ToString("yyyy-MM-dd");
        var to = today.ToString("yyyy-MM-dd");
        var page = await client.ListApplicationsAsync($"?from={from}&to={to}");

        Assert.Equal(2, page.TotalCount);
        Assert.Equal(new[] { "Recent", "Middle" }, page.Items.Select(item => item.Company).ToArray());
    }

    [Fact]
    public async Task List_pages_its_results()
    {
        var client = await factory.CreateSignedInClientAsync();
        for (var index = 0; index < 3; index++)
        {
            await client.CreateApplicationAsync(TestClient.SampleApplication($"Company {index}"));
        }

        var page = await client.ListApplicationsAsync("?page=2&pageSize=2");

        Assert.Equal(3, page.TotalCount);
        Assert.Equal(2, page.TotalPages);
        Assert.Single(page.Items);
    }

    [Fact]
    public async Task Stats_counts_applications_per_status()
    {
        var client = await factory.CreateSignedInClientAsync();
        await client.CreateApplicationAsync(TestClient.SampleApplication("A", ApplicationStatus.Applied));
        await client.CreateApplicationAsync(TestClient.SampleApplication("B", ApplicationStatus.Applied));
        await client.CreateApplicationAsync(TestClient.SampleApplication("C", ApplicationStatus.Interview));

        var stats = await client.GetStatsAsync();

        Assert.Equal(3, stats.Total);
        Assert.Equal(2, stats.ByStatus["Applied"]);
        Assert.Equal(1, stats.ByStatus["Interview"]);
        Assert.Equal(0, stats.ByStatus["Offer"]);
        Assert.Equal(0, stats.ByStatus["Withdrawn"]);
    }

    [Fact]
    public async Task Create_without_a_company_returns_a_validation_problem()
    {
        var client = await factory.CreateSignedInClientAsync();
        var request = TestClient.SampleApplication();
        request.Company = "";

        var response = await client.PostApplicationAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetailsShape>(TestClient.Json);
        Assert.NotNull(problem);
        Assert.Contains("Company", problem!.Errors.Keys);
    }

    [Fact]
    public async Task Create_with_an_unknown_status_returns_a_validation_problem()
    {
        var client = await factory.CreateSignedInClientAsync();

        var response = await client.PostAsync(
            "/api/applications",
            new StringContent(
                """{"company":"Acme","roleTitle":".NET Developer","status":"NotAStatus"}""",
                System.Text.Encoding.UTF8,
                "application/json"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Get_by_id_returns_404_for_an_unknown_id()
    {
        var client = await factory.CreateSignedInClientAsync();

        var response = await client.GetAsync($"/api/applications/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private sealed class ValidationProblemDetailsShape
    {
        public Dictionary<string, string[]> Errors { get; set; } = new();
    }
}
