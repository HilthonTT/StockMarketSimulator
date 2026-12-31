using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using Api.FunctionalTests.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Modules.Users.Contracts.Users;
using Modules.Users.Infrastructure.Authentication;
using Modules.Users.Infrastructure.Database;

namespace Api.FunctionalTests.Security;

public sealed partial class AccountSecurityTests(FunctionalTestWebAppFactory factory) : BaseFunctionalTest(factory)
{
    private const string Auth = "api/v1/authentication";
    private const string NewPassword = "N3w-passw0rd!";
    private const string ResetSubject = "Reset your password";

    [Fact]
    public async Task TwoFactor_Should_GuardSignIn_AndAcceptEachCodeOnce()
    {
        Account account = await CreateAsync();
        (byte[] secret, long step, IReadOnlyList<string> recoveryCodes) = await EnableTwoFactorAsync(account);

        await AssertProblemAsync(await LoginAsync(account.Email, Password), "Users.TwoFactorRequired");

        // A wrong password must not reveal that a code would be asked for.
        await AssertProblemAsync(await LoginAsync(account.Email, "Wrong-passw0rd"), "Users.InvalidCredentials");

        // The code that confirmed the setup is used up.
        await AssertProblemAsync(await LoginAsync(account.Email, Password, Code(secret, step)), "Users.InvalidTwoFactorCode");

        string next = Code(secret, step + 1);
        HttpResponseMessage[] parallel = await Task.WhenAll(
            Enumerable.Range(0, 4).Select(_ => LoginAsync(account.Email, Password, next)));
        Assert.Single(parallel, response => response.StatusCode == HttpStatusCode.OK);

        Assert.Equal(HttpStatusCode.OK, (await LoginAsync(account.Email, Password, recoveryCodes[0])).StatusCode);
        await AssertProblemAsync(await LoginAsync(account.Email, Password, recoveryCodes[0]), "Users.InvalidTwoFactorCode");

        TwoFactorStatusResponse status = await StatusAsync(account);
        Assert.Equal(new TwoFactorStatusResponse(true, 9), status);
    }

    [Fact]
    public async Task TwoFactor_Should_StayOff_UntilACodeConfirmsTheSetup()
    {
        Account account = await CreateAsync();

        await AssertProblemAsync(
            await account.Client.PostAsJsonAsync($"{account.TwoFactorUrl}/setup", new SetUpTwoFactorRequest("Wrong-passw0rd")),
            "Users.IncorrectPassword");

        (await account.Client.PostAsJsonAsync($"{account.TwoFactorUrl}/setup", new SetUpTwoFactorRequest(Password)))
            .EnsureSuccessStatusCode();
        await AssertProblemAsync(
            await account.Client.PostAsJsonAsync($"{account.TwoFactorUrl}/enable", new EnableTwoFactorRequest("not-it")),
            "Users.InvalidTwoFactorCode");

        Assert.False((await StatusAsync(account)).Enabled);
        Assert.Equal(HttpStatusCode.OK, (await LoginAsync(account.Email, Password)).StatusCode);
    }

    [Fact]
    public async Task TwoFactor_Should_NeedPasswordAndCode_ToTurnOff()
    {
        Account account = await CreateAsync();
        (_, _, IReadOnlyList<string> recoveryCodes) = await EnableTwoFactorAsync(account);
        string url = $"{account.TwoFactorUrl}/disable";

        await AssertProblemAsync(
            await account.Client.PostAsJsonAsync(url, new DisableTwoFactorRequest("Wrong-passw0rd", recoveryCodes[0])),
            "Users.IncorrectPassword");
        await AssertProblemAsync(
            await account.Client.PostAsJsonAsync(url, new DisableTwoFactorRequest(Password, "000-000")),
            "Users.InvalidTwoFactorCode");

        // Replacing the secret would be a way around both.
        await AssertProblemAsync(
            await account.Client.PostAsJsonAsync($"{account.TwoFactorUrl}/setup", new SetUpTwoFactorRequest(Password)),
            "Users.TwoFactorAlreadyEnabled");

        (await account.Client.PostAsJsonAsync(url, new DisableTwoFactorRequest(Password, recoveryCodes[0]))).EnsureSuccessStatusCode();

        Assert.Equal(new TwoFactorStatusResponse(false, 0), await StatusAsync(account));
        Assert.Equal(HttpStatusCode.OK, (await LoginAsync(account.Email, Password)).StatusCode);
    }

    [Fact]
    public async Task TwoFactor_Should_LockTheAccount_AfterRepeatedWrongCodes()
    {
        Account account = await CreateAsync();
        (byte[] secret, long step, _) = await EnableTwoFactorAsync(account);

        for (int attempt = 0; attempt < 10; attempt++)
        {
            // Knowing the password must not reset the count between guesses.
            await LoginAsync(account.Email, Password);
            await LoginAsync(account.Email, Password, "wrong");
        }

        await AssertProblemAsync(
            await LoginAsync(account.Email, Password, Code(secret, step + 1)), "Users.InvalidCredentials");
    }

    [Fact]
    public async Task TwoFactor_Should_BeOutOfReachForOtherUsers()
    {
        Account victim = await CreateAsync();
        Account attacker = await CreateAsync();

        HttpResponseMessage[] responses =
        [
            await attacker.Client.GetAsync(victim.TwoFactorUrl),
            await attacker.Client.PostAsJsonAsync($"{victim.TwoFactorUrl}/setup", new SetUpTwoFactorRequest(Password)),
            await attacker.Client.PostAsJsonAsync($"{victim.TwoFactorUrl}/enable", new EnableTwoFactorRequest("123456")),
            await attacker.Client.PostAsJsonAsync($"{victim.TwoFactorUrl}/disable", new DisableTwoFactorRequest(Password, "123456")),
        ];

        Assert.All(responses, response => Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode));
        Assert.Equal(HttpStatusCode.Unauthorized, (await Client.GetAsync(victim.TwoFactorUrl)).StatusCode);
    }

    [Fact]
    public async Task PasswordReset_Should_ReplaceThePassword_AndEndEverySession()
    {
        Account account = await CreateAsync();
        string token = await RequestResetAsync(account.Email);

        // A rejected password must leave the link usable.
        Assert.Equal(HttpStatusCode.BadRequest, (await ResetAsync(token, "short")).StatusCode);

        HttpResponseMessage[] parallel = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => ResetAsync(token, NewPassword)));
        Assert.Single(parallel, response => response.StatusCode == HttpStatusCode.NoContent);

        await AssertProblemAsync(await ResetAsync(token, NewPassword), "Users.InvalidPasswordResetToken");
        await AssertProblemAsync(await LoginAsync(account.Email, Password), "Users.InvalidCredentials");
        Assert.Equal(HttpStatusCode.OK, (await LoginAsync(account.Email, NewPassword)).StatusCode);

        HttpResponseMessage refresh = await Client.PostAsJsonAsync(
            $"{Auth}/refresh-tokens", new { refreshToken = account.Tokens.RefreshToken });
        Assert.False(refresh.IsSuccessStatusCode);
    }

    [Fact]
    public async Task PasswordReset_Should_NotBypassTwoFactor()
    {
        Account account = await CreateAsync();
        await EnableTwoFactorAsync(account);

        (await ResetAsync(await RequestResetAsync(account.Email), NewPassword)).EnsureSuccessStatusCode();

        await AssertProblemAsync(await LoginAsync(account.Email, NewPassword), "Users.TwoFactorRequired");
    }

    [Fact]
    public async Task PasswordReset_Should_RejectAnExpiredLink()
    {
        Account account = await CreateAsync();
        string token = await RequestResetAsync(account.Email);

        using (IServiceScope scope = Factory.Services.CreateScope())
        {
            DateTime past = DateTime.UtcNow.AddMinutes(-1);
            await scope.ServiceProvider.GetRequiredService<UsersDbContext>().Database.ExecuteSqlAsync(
                $"UPDATE users.password_reset_tokens SET expires_on_utc = {past} WHERE user_id = {account.UserId}");
        }

        await AssertProblemAsync(await ResetAsync(token, NewPassword), "Users.InvalidPasswordResetToken");
    }

    [Fact]
    public async Task ForgotPassword_Should_AnswerTheSameForUnknownAddresses_AndMailOncePerMinute()
    {
        Account account = await CreateAsync();

        foreach (string email in new[] { account.Email, account.Email, "nobody@test.com" })
        {
            HttpResponseMessage response = await Client.PostAsJsonAsync($"{Auth}/forgot-password", new ForgotPasswordRequest(email));
            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        }

        await Factory.Emails.WaitForAsync(account.Email, ResetSubject);
        await Task.Delay(500);

        Assert.Equal(1, Factory.Emails.Count(account.Email, ResetSubject));
        Assert.Equal(0, Factory.Emails.Count("nobody@test.com", ResetSubject));
    }

    private static string Code(byte[] secret, long step) => TwoFactorAuthenticator.ComputeCode(secret, step);

    private async Task<Account> CreateAsync()
    {
        (Guid userId, TokenResponse tokens) = await RegisterAndLoginAsync();
        string email = (await GetUserByIdAsync(userId))!.Email.Value;

        return new Account(userId, email, tokens, CreateAuthenticatedClient(tokens.AccessToken));
    }

    private static async Task<(byte[] Secret, long Step, IReadOnlyList<string> RecoveryCodes)> EnableTwoFactorAsync(Account account)
    {
        HttpResponseMessage setup = await account.Client.PostAsJsonAsync(
            $"{account.TwoFactorUrl}/setup", new SetUpTwoFactorRequest(Password));
        setup.EnsureSuccessStatusCode();
        byte[] secret = TwoFactorAuthenticator.FromBase32((await setup.Content.ReadFromJsonAsync<TwoFactorSetupResponse>())!.Secret);

        long step = DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 30;
        HttpResponseMessage enable = await account.Client.PostAsJsonAsync(
            $"{account.TwoFactorUrl}/enable", new EnableTwoFactorRequest(Code(secret, step)));
        enable.EnsureSuccessStatusCode();

        return (secret, step, (await enable.Content.ReadFromJsonAsync<RecoveryCodesResponse>())!.RecoveryCodes);
    }

    private static async Task<TwoFactorStatusResponse> StatusAsync(Account account) =>
        (await account.Client.GetFromJsonAsync<TwoFactorStatusResponse>(account.TwoFactorUrl))!;

    private async Task<string> RequestResetAsync(string email)
    {
        (await Client.PostAsJsonAsync($"{Auth}/forgot-password", new ForgotPasswordRequest(email))).EnsureSuccessStatusCode();

        string body = (await Factory.Emails.WaitForAsync(email, ResetSubject)).Body;
        Match link = ResetLink().Match(body);
        Assert.True(link.Success, body);

        return Uri.UnescapeDataString(link.Groups[1].Value);
    }

    private Task<HttpResponseMessage> ResetAsync(string token, string password) =>
        Client.PostAsJsonAsync($"{Auth}/reset-password", new ResetPasswordRequest(token, password));

    private Task<HttpResponseMessage> LoginAsync(string email, string password, string? code = null) =>
        Client.PostAsJsonAsync($"{Auth}/login", new LoginRequest(email, password, code));

    private static async Task AssertProblemAsync(HttpResponseMessage response, string code)
    {
        string body = await response.Content.ReadAsStringAsync();

        Assert.False(response.IsSuccessStatusCode, body);
        Assert.Contains($"\"{code}\"", body, StringComparison.Ordinal);
    }

    [GeneratedRegex("http://localhost:3000/reset-password#token=([^\"]+)")]
    private static partial Regex ResetLink();

    private sealed record Account(Guid UserId, string Email, TokenResponse Tokens, HttpClient Client)
    {
        public string TwoFactorUrl => $"{Auth}/{UserId}/two-factor";
    }
}
