using Aspire.Hosting.Azure;
using Aspire.Hosting.Dotnet;
using StockMarketSimulator.AppHost;

IDistributedApplicationBuilder builder = DistributedApplication.CreateBuilder(args);

IResourceBuilder<PostgresServerResource> postgres = builder.AddPostgres("stockmarketsimulator-db")
    .WithDataVolume()
    .WithPgAdmin();

IResourceBuilder<RedisResource> redis = builder.AddRedis("stockmarketsimulator-redis")
    .WithDataVolume();

IResourceBuilder<RabbitMQServerResource> rabbitMq = builder.AddRabbitMQ("stockmarketsimulator-rabbitmq")
    .WithDataVolume();

IResourceBuilder<AzureBlobStorageResource> storage = builder
    .AddAzureStorage("stockmarketsimulator-storage")
    .RunAsEmulator(azurite => azurite.WithLifetime(ContainerLifetime.Persistent))
    .AddBlobs("stockmarketsimulator-blobs"); // <- The connection string

IResourceBuilder<DotnetProjectResource> webApi = // The "https" profile exposes both https://localhost:7081 and http://localhost:5000 (used by the web client).
builder.AddDotnetProject("web-api", "../Web.Api/Web.Api.csproj", options => options.LaunchProfileName = "https")
    .WithSwaggerUI()
    .WithScalar()
    .WithRedoc()
    .WithReference(postgres)
    .WithReference(redis)
    .WithReference(rabbitMq)
    .WithReference(storage)
    .WaitFor(postgres)
    .WaitFor(redis)
    .WaitFor(rabbitMq);

// The proxy forwards to whatever endpoint Aspire assigns to the API instead of a hard-coded port.
builder.AddDotnetProject("yarp-proxy", "../Yarp.Proxy/Yarp.Proxy.csproj")
    .WithEnvironment(
        "ReverseProxy__Clusters__stock-market-simulator-cluster__Destinations__destination1__Address",
        webApi.GetEndpoint("https"))
    .WaitFor(webApi);

await builder.Build().RunAsync();
