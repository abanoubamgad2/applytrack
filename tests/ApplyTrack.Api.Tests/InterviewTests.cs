using System.Net;
using System.Net.Http.Json;
using ApplyTrack.Api.Contracts;
using ApplyTrack.Domain.Enums;

namespace ApplyTrack.Api.Tests;

public sealed class InterviewTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Create_attaches_an_interview_to_the_application()
    {
        var client = await factory.CreateSignedInClientAsync();
        var application = await client.CreateApplicationAsync(TestClient.SampleApplication("Valeo"));
        var scheduledAt = new DateTimeOffset(2026, 1, 15, 10, 30, 0, TimeSpan.FromHours(2));

        var response = await client.PostAsJsonAsync(
            $"/api/applications/{application.Id}/interviews",
            TestClient.SampleInterview(scheduledAt, InterviewType.Onsite),
            TestClient.Json);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var interview = await response.Content.ReadFromJsonAsync<InterviewResponse>(TestClient.Json);
        Assert.Equal(application.Id, interview!.ApplicationId);
        Assert.Equal(scheduledAt, interview.ScheduledAt);
        Assert.Equal(InterviewType.Onsite, interview.Type);
    }

    [Fact]
    public async Task List_returns_the_interviews_in_time_order()
    {
        var client = await factory.CreateSignedInClientAsync();
        var application = await client.CreateApplicationAsync(TestClient.SampleApplication());

        await client.PostAsJsonAsync(
            $"/api/applications/{application.Id}/interviews",
            TestClient.SampleInterview(DateTimeOffset.UtcNow.AddDays(5)),
            TestClient.Json);
        await client.PostAsJsonAsync(
            $"/api/applications/{application.Id}/interviews",
            TestClient.SampleInterview(DateTimeOffset.UtcNow.AddDays(1)),
            TestClient.Json);

        var response = await client.GetAsync($"/api/applications/{application.Id}/interviews");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var interviews = await response.Content.ReadFromJsonAsync<List<InterviewResponse>>(TestClient.Json);
        Assert.Equal(2, interviews!.Count);
        Assert.True(interviews[0].ScheduledAt < interviews[1].ScheduledAt);
    }

    [Fact]
    public async Task Update_changes_the_interview()
    {
        var client = await factory.CreateSignedInClientAsync();
        var application = await client.CreateApplicationAsync(TestClient.SampleApplication());
        var created = await CreateInterviewAsync(client, application.Id);

        var newTime = DateTimeOffset.UtcNow.AddDays(10);
        var response = await client.PutAsJsonAsync(
            $"/api/applications/{application.Id}/interviews/{created.Id}",
            TestClient.SampleInterview(newTime, InterviewType.Phone),
            TestClient.Json);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = await response.Content.ReadFromJsonAsync<InterviewResponse>(TestClient.Json);
        Assert.Equal(InterviewType.Phone, updated!.Type);
        Assert.Equal(newTime.ToUnixTimeSeconds(), updated.ScheduledAt.ToUnixTimeSeconds());
    }

    [Fact]
    public async Task Delete_removes_the_interview()
    {
        var client = await factory.CreateSignedInClientAsync();
        var application = await client.CreateApplicationAsync(TestClient.SampleApplication());
        var created = await CreateInterviewAsync(client, application.Id);

        var deleteResponse = await client.DeleteAsync($"/api/applications/{application.Id}/interviews/{created.Id}");
        var getResponse = await client.GetAsync($"/api/applications/{application.Id}/interviews/{created.Id}");

        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, getResponse.StatusCode);
    }

    [Fact]
    public async Task Create_without_a_date_returns_a_validation_problem()
    {
        var client = await factory.CreateSignedInClientAsync();
        var application = await client.CreateApplicationAsync(TestClient.SampleApplication());

        var response = await client.PostAsJsonAsync(
            $"/api/applications/{application.Id}/interviews",
            new InterviewRequest { Type = InterviewType.Video },
            TestClient.Json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Interviews_of_an_unknown_application_return_404()
    {
        var client = await factory.CreateSignedInClientAsync();

        var response = await client.GetAsync($"/api/applications/{Guid.NewGuid()}/interviews");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private static async Task<InterviewResponse> CreateInterviewAsync(HttpClient client, Guid applicationId)
    {
        var response = await client.PostAsJsonAsync(
            $"/api/applications/{applicationId}/interviews",
            TestClient.SampleInterview(),
            TestClient.Json);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<InterviewResponse>(TestClient.Json))!;
    }
}
