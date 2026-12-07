using System.Net;
using System.Net.Http.Json;
using ApplyTrack.Api.Contracts;
using ApplyTrack.Domain.Enums;

namespace ApplyTrack.Api.Tests;

/// <summary>
/// The rule this project lives or dies by: a signed-in user only ever sees their own data.
/// Each test gives user A a record and asks user B for it, expecting a 404 rather than a 403
/// so the API does not even confirm that someone else's record exists.
/// </summary>
public sealed class AuthorizationTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Another_user_cannot_read_your_application()
    {
        var owner = await factory.CreateSignedInClientAsync();
        var stranger = await factory.CreateSignedInClientAsync();
        var application = await owner.CreateApplicationAsync(TestClient.SampleApplication("Private Co"));

        var response = await stranger.GetAsync($"/api/applications/{application.Id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Another_user_cannot_update_your_application()
    {
        var owner = await factory.CreateSignedInClientAsync();
        var stranger = await factory.CreateSignedInClientAsync();
        var application = await owner.CreateApplicationAsync(TestClient.SampleApplication("Private Co"));

        var response = await stranger.PutApplicationAsync(application.Id, TestClient.SampleApplication("Hijacked"));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var stillThere = await owner.GetAsync($"/api/applications/{application.Id}");
        var fetched = await stillThere.Content.ReadFromJsonAsync<ApplicationResponse>(TestClient.Json);
        Assert.Equal("Private Co", fetched!.Company);
    }

    [Fact]
    public async Task Another_user_cannot_delete_your_application()
    {
        var owner = await factory.CreateSignedInClientAsync();
        var stranger = await factory.CreateSignedInClientAsync();
        var application = await owner.CreateApplicationAsync(TestClient.SampleApplication("Private Co"));

        var response = await stranger.DeleteAsync($"/api/applications/{application.Id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await owner.GetAsync($"/api/applications/{application.Id}")).StatusCode);
    }

    [Fact]
    public async Task Your_list_never_includes_another_users_applications()
    {
        var owner = await factory.CreateSignedInClientAsync();
        var stranger = await factory.CreateSignedInClientAsync();
        await owner.CreateApplicationAsync(TestClient.SampleApplication("Owner Co"));
        await stranger.CreateApplicationAsync(TestClient.SampleApplication("Stranger Co"));

        var page = await stranger.ListApplicationsAsync();

        Assert.Equal(1, page.TotalCount);
        Assert.Equal("Stranger Co", page.Items.Single().Company);
    }

    [Fact]
    public async Task Your_stats_never_count_another_users_applications()
    {
        var owner = await factory.CreateSignedInClientAsync();
        var stranger = await factory.CreateSignedInClientAsync();
        await owner.CreateApplicationAsync(TestClient.SampleApplication("Owner Co", ApplicationStatus.Offer));

        var stats = await stranger.GetStatsAsync();

        Assert.Equal(0, stats.Total);
        Assert.Equal(0, stats.ByStatus["Offer"]);
    }

    [Fact]
    public async Task Another_user_cannot_add_an_interview_to_your_application()
    {
        var owner = await factory.CreateSignedInClientAsync();
        var stranger = await factory.CreateSignedInClientAsync();
        var application = await owner.CreateApplicationAsync(TestClient.SampleApplication("Private Co"));

        var response = await stranger.PostAsJsonAsync(
            $"/api/applications/{application.Id}/interviews",
            TestClient.SampleInterview(),
            TestClient.Json);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Another_user_cannot_read_your_interviews()
    {
        var owner = await factory.CreateSignedInClientAsync();
        var stranger = await factory.CreateSignedInClientAsync();
        var application = await owner.CreateApplicationAsync(TestClient.SampleApplication("Private Co"));
        await owner.PostAsJsonAsync(
            $"/api/applications/{application.Id}/interviews",
            TestClient.SampleInterview(),
            TestClient.Json);

        var response = await stranger.GetAsync($"/api/applications/{application.Id}/interviews");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
