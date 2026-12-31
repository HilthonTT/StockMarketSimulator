using Application.Abstractions.Emails;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Testcontainers.Azurite;
using Testcontainers.PostgreSql;
using Testcontainers.RabbitMq;
using Testcontainers.Redis;

namespace Api.FunctionalTests.Abstractions;

public sealed class FunctionalTestWebAppFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _dbContainer = new PostgreSqlBuilder("postgres:17-alpine")
       .WithDatabase("runtrackr")
       .WithUsername("postgres")
       .WithPassword("postgres")
       .Build();

    private readonly RedisContainer _redisContainer = new RedisBuilder("redis:7.4-alpine")
        .Build();

    private readonly RabbitMqContainer _rabbitMqContainer = new RabbitMqBuilder("rabbitmq:4-management-alpine")
       .Build();

    private readonly AzuriteContainer _azuriteContainer = new AzuriteBuilder("mcr.microsoft.com/azure-storage/azurite:3.35.0")
        .Build();

    /// <summary>Everything the app tried to email; nothing leaves the machine.</summary>
    public CapturingEmailService Emails { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureTestServices(services => services.Replace(ServiceDescriptor.Singleton<IEmailService>(Emails)));

        builder.UseSetting("ConnectionStrings:stockmarketsimulator-db", _dbContainer.GetConnectionString());
        builder.UseSetting("ConnectionStrings:stockmarketsimulator-redis", _redisContainer.GetConnectionString());
        builder.UseSetting("ConnectionStrings:stockmarketsimulator-blobs", _azuriteContainer.GetConnectionString());
        builder.UseSetting("ConnectionStrings:stockmarketsimulator-rabbitmq", _rabbitMqContainer.GetConnectionString());

        builder.UseSetting("Jwt:Secret", "super-duper-secret-value-that-should-be-in-user-secrets");
        builder.UseSetting("Jwt:Issuer", "stock-market-simulator");
        builder.UseSetting("Jwt:Audience", "investors");
        builder.UseSetting("Jwt:ExpirationInMinutes", "60");
        builder.UseSetting("App:PublicApiUrl", "http://localhost:5000");
        builder.UseSetting("App:PublicWebUrl", "http://localhost:3000");
        builder.UseSetting("TwoFactor:EncryptionKey", "functional-tests-two-factor-key-0123456789");
        builder.UseSetting("Users:AutoVerifyEmail", "false");

        builder.UseSetting("Stocks:ApiUrl", "https://www.alphavantage.co/query");
        builder.UseSetting("Stocks:ApiKey", "your-api-key-for-tests");

        builder.UseSetting("Email:SenderDisplayName", "Test Sender");
        builder.UseSetting("Email:SenderEmail", "test@ethereal.email");
        builder.UseSetting("Email:SmtpPassword", "your-smtp-password");
        builder.UseSetting("Email:SmtpServer", "smtp.ethereal.email");
        builder.UseSetting("Email:SmtpPort", "587");

        builder.UseSetting("StockUpdateOptions:UpdateIntervalInSeconds", "1");
        builder.UseSetting("StockUpdateOptions:MaxPercentageChange", "0.002");

        // Every test client shares one IP.
        builder.UseSetting("RateLimiting:AuthenticationPerMinute", "1000");
        builder.UseSetting("Cors:AllowedOrigin", "http://localhost:5173");
    }

    public async Task InitializeAsync()
    {
        await Task.WhenAll(
            _dbContainer.StartAsync(),
            _redisContainer.StartAsync(),
            _azuriteContainer.StartAsync(),
            _rabbitMqContainer.StartAsync());
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await Task.WhenAll(
            _dbContainer.StopAsync(),
            _redisContainer.StopAsync(),
            _azuriteContainer.StopAsync(),
            _rabbitMqContainer.StopAsync());
    }
}
