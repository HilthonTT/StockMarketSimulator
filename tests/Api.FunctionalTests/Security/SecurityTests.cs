using System.Net;
using System.Net.Http.Json;
using Api.FunctionalTests.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Modules.Users.Contracts.Users;
using Modules.Users.Infrastructure.Database;

namespace Api.FunctionalTests.Security;

public sealed class SecurityTests(FunctionalTestWebAppFactory factory) : BaseFunctionalTest(factory)
{
    private const string LoginUrl = "api/v1/authentication/login";

    [Fact]
    public async Task Login_Should_LockTheAccount_AfterRepeatedFailures_AndUnlockLater()
    {
        (Guid userId, _) = await RegisterAndLoginAsync();
        string email = (await GetUserByIdAsync(userId))!.Email.Value;

        // Parallel guesses must all be counted.
        await Task.WhenAll(Enumerable.Range(0, 10).Select(_ =>
            Client.PostAsJsonAsync(LoginUrl, new LoginRequest(email, "Wrong-passw0rd"))));

        HttpResponseMessage locked = await Client.PostAsJsonAsync(LoginUrl, new LoginRequest(email, Password));
        Assert.Equal(HttpStatusCode.NotFound, locked.StatusCode);

        using (IServiceScope scope = Factory.Services.CreateScope())
        {
            UsersDbContext dbContext = scope.ServiceProvider.GetRequiredService<UsersDbContext>();
            DateTime past = DateTime.UtcNow.AddMinutes(-1);
            await dbContext.Database.ExecuteSqlAsync($"UPDATE users.users SET lockout_end_utc = {past} WHERE id = {userId}");
        }

        HttpResponseMessage unlocked = await Client.PostAsJsonAsync(LoginUrl, new LoginRequest(email, Password));
        Assert.Equal(HttpStatusCode.OK, unlocked.StatusCode);
    }

    [Fact]
    public async Task Login_Should_AnswerTheSame_ForUnknownEmailAndWrongPassword()
    {
        (Guid userId, _) = await RegisterAndLoginAsync();
        string email = (await GetUserByIdAsync(userId))!.Email.Value;

        HttpResponseMessage wrong = await Client.PostAsJsonAsync(LoginUrl, new LoginRequest(email, "Wrong-passw0rd"));
        HttpResponseMessage unknown = await Client.PostAsJsonAsync(LoginUrl, new LoginRequest("nobody@test.com", Password));

        Assert.Equal(wrong.StatusCode, unknown.StatusCode);
        Assert.Equal(await TitleAsync(wrong), await TitleAsync(unknown));
    }

    [Fact]
    public async Task ResendVerification_Should_NotRevealWhetherAnAccountExists()
    {
        HttpResponseMessage response = await Client.PostAsJsonAsync(
            "api/v1/authentication/resend-email-verification",
            new ResendEmailVerificationRequest("nobody@test.com"));

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task Shorten_Should_RequireSignIn()
    {
        HttpResponseMessage response = await Client.PostAsync("api/v1/shorten?url=https://evil.example", content: null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Users_Should_NotReadEachOthersData()
    {
        (Guid victim, _) = await RegisterAndLoginAsync();
        (_, TokenResponse attacker) = await RegisterAndLoginAsync();
        HttpClient client = CreateAuthenticatedClient(attacker.AccessToken);

        foreach (string path in new[] { "budget", "positions", "orders", "progress", "transactions?pageSize=10", "auditlogs?page=1&pageSize=10" })
        {
            HttpResponseMessage response = await client.GetAsync($"api/v1/users/{victim}/{path}");
            Assert.True(response.StatusCode == HttpStatusCode.Forbidden, $"{path}: {response.StatusCode}");
        }
    }

    [Fact]
    public async Task Responses_Should_CarrySecurityHeaders()
    {
        HttpResponseMessage response = await Client.GetAsync("api/v1/users/me");

        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("DENY", response.Headers.GetValues("X-Frame-Options").Single());
        Assert.False(response.Headers.Contains("Server"));
    }

    [Theory]
    [InlineData("http://localhost:5173", true)]
    [InlineData("https://evil.example", false)]
    public async Task Cors_Should_AllowOnlyTheConfiguredOrigin(string origin, bool allowed)
    {
        using var request = new HttpRequestMessage(HttpMethod.Options, "stocks-feed/negotiate");
        request.Headers.Add("Origin", origin);
        request.Headers.Add("Access-Control-Request-Method", "POST");

        HttpResponseMessage response = await Client.SendAsync(request);

        Assert.Equal(allowed, response.Headers.Contains("Access-Control-Allow-Origin"));
    }

    private static async Task<string?> TitleAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<Dictionary<string, object>>())!["title"].ToString();
}
