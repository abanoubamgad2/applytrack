using System.Net;
using System.Net.Http.Json;
using ApplyTrack.Api.Contracts;

namespace ApplyTrack.Api.Tests;

public sealed class AuthTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Register_returns_a_token_and_the_user_id()
    {
        var client = factory.CreateClient();
        var email = $"new-user-{Guid.NewGuid():N}@example.com";

        var response = await client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest { Email = email, Password = TestClient.DefaultPassword },
            TestClient.Json);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var auth = await response.Content.ReadFromJsonAsync<AuthResponse>(TestClient.Json);
        Assert.NotNull(auth);
        Assert.False(string.IsNullOrWhiteSpace(auth!.Token));
        Assert.Equal(email, auth.Email);
        Assert.NotEqual(Guid.Empty, auth.UserId);
        Assert.True(auth.ExpiresAtUtc > DateTimeOffset.UtcNow);
    }

    [Fact]
    public async Task Register_rejects_an_email_that_already_has_an_account()
    {
        var client = factory.CreateClient();
        var email = $"duplicate-{Guid.NewGuid():N}@example.com";
        var request = new RegisterRequest { Email = email, Password = TestClient.DefaultPassword };

        var first = await client.PostAsJsonAsync("/api/auth/register", request, TestClient.Json);
        var second = await client.PostAsJsonAsync("/api/auth/register", request, TestClient.Json);

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }

    [Theory]
    [InlineData("short")]
    [InlineData("allletters")]
    [InlineData("12345678")]
    public async Task Register_rejects_a_weak_password(string password)
    {
        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest { Email = $"weak-{Guid.NewGuid():N}@example.com", Password = password },
            TestClient.Json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Login_returns_a_token_for_valid_credentials()
    {
        var client = factory.CreateClient();
        var email = $"login-{Guid.NewGuid():N}@example.com";
        await client.RegisterAsync(email);

        var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest { Email = email, Password = TestClient.DefaultPassword },
            TestClient.Json);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var auth = await response.Content.ReadFromJsonAsync<AuthResponse>(TestClient.Json);
        Assert.False(string.IsNullOrWhiteSpace(auth!.Token));
    }

    [Fact]
    public async Task Login_rejects_a_wrong_password()
    {
        var client = factory.CreateClient();
        var email = $"wrong-password-{Guid.NewGuid():N}@example.com";
        await client.RegisterAsync(email);

        var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest { Email = email, Password = "NotThePassword1" },
            TestClient.Json);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_rejects_an_unknown_email()
    {
        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest { Email = $"nobody-{Guid.NewGuid():N}@example.com", Password = TestClient.DefaultPassword },
            TestClient.Json);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Applications_endpoint_requires_a_token()
    {
        var client = factory.CreateClient();

        var response = await client.GetAsync("/api/applications");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Applications_endpoint_rejects_a_garbage_token()
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new("Bearer", "not-a-real-token");

        var response = await client.GetAsync("/api/applications");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
