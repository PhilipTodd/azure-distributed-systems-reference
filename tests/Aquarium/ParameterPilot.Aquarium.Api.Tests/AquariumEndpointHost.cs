using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using ParameterPilot.Aquarium.Infrastructure.Persistence;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using ParameterPilot.Aquarium.Application.Abstractions;
using ParameterPilot.Aquarium.Domain.Tanks;
using ParameterPilot.Aquarium.Domain.Users;

namespace ParameterPilot.Aquarium.Api.Tests;

internal sealed class AquariumEndpointHost(string? connectionString = null, bool useSqlRuntimePrincipal = false) : WebApplicationFactory<Program>
{
    private const string Tenant = "11111111-1111-1111-1111-111111111111";
    private const string Aquarium = "22222222-2222-2222-2222-222222222222";
    private const string Ui = "33333333-3333-3333-3333-333333333333";
    private const string Tracking = "44444444-4444-4444-4444-444444444444";
    private const string Issuer = $"https://{Tenant}.ciamlogin.com/{Tenant}/v2.0";

    private readonly RSA _rsa = RSA.Create(2048);
    public TestAquariumStores Stores { get; } = new(Tenant);
    public string OwnerRead => Token(Stores.Owner.ExternalIdentity.ObjectId, Ui, "Aquarium.Read");
    public string OwnerWrite => Token(Stores.Owner.ExternalIdentity.ObjectId, Ui, "Aquarium.Write");
    public string OtherRead => Token(Stores.Other.ExternalIdentity.ObjectId, Ui, "Aquarium.Read");
    public string OtherWrite => Token(Stores.Other.ExternalIdentity.ObjectId, Ui, "Aquarium.Write");
    public string TrackingRead => Token(Stores.Owner.ExternalIdentity.ObjectId, Tracking, "Aquarium.Read");
    public string OtherTrackingRead => Token(Stores.Other.ExternalIdentity.ObjectId, Tracking, "Aquarium.Read");
    public string UnmappedRead => Token(Guid.NewGuid().ToString("D"), Ui, "Aquarium.Read");

    public HttpClient CreateSecureClient() => CreateClient(new WebApplicationFactoryClientOptions
    {
        BaseAddress = new Uri("https://localhost"),
        AllowAutoRedirect = false
    });

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ExternalIdentity:Instance", "https://aquarium-test.ciamlogin.com/");
        builder.UseSetting("ExternalIdentity:TenantId", Tenant);
        builder.UseSetting("ExternalIdentity:ClientId", Aquarium);
        builder.UseSetting("ExternalIdentity:UiClientId", Ui);
        builder.UseSetting("ExternalIdentity:TrackingClientId", Tracking);
        if (connectionString is not null)
        {
            builder.UseSetting("ConnectionStrings:Aquarium", connectionString);
        }

        builder.ConfigureTestServices(services =>
        {
            var metadata = new OpenIdConnectConfiguration { Issuer = Issuer };
            metadata.SigningKeys.Add(new RsaSecurityKey(_rsa) { KeyId = "endpoint-test" });
            services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
                options.ConfigurationManager = new StaticConfigurationManager<OpenIdConnectConfiguration>(metadata));

            if (useSqlRuntimePrincipal)
            {
                services.AddDbContext<AquariumDbContext>(options => options.AddInterceptors(new RuntimePrincipal()));
            }

            if (connectionString is null)
            {
                services.RemoveAll<IUserIdentityStore>();
                services.RemoveAll<IUserProfileStore>();
                services.RemoveAll<ITankStore>();
                services.AddSingleton<IUserIdentityStore>(Stores);
                services.AddSingleton<IUserProfileStore>(Stores);
                services.AddSingleton<ITankStore>(Stores);
            }
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _rsa.Dispose();
        }
    }

    private string Token(string subject, string caller, string scopes)
    {
        var now = DateTime.UtcNow;
        var token = new JwtSecurityToken(Issuer, Aquarium,
            [new Claim("ver", "2.0"), new Claim("tid", Tenant), new Claim("oid", subject),
             new Claim("azp", caller), new Claim("scp", scopes)],
            now.AddMinutes(-2), now.AddMinutes(10),
            new SigningCredentials(new RsaSecurityKey(_rsa) { KeyId = "endpoint-test" }, SecurityAlgorithms.RsaSha256));
        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private sealed class RuntimePrincipal : DbConnectionInterceptor
    {
        public override async Task ConnectionOpenedAsync(
            DbConnection connection, ConnectionEndEventData eventData, CancellationToken cancellationToken = default)
        {
            await using var command = connection.CreateCommand();
            command.CommandText = "EXECUTE AS USER = 'AquariumLocalRuntime'";
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
    }

    internal sealed class TestAquariumStores(string tenant) : IUserIdentityStore, IUserProfileStore, ITankStore
    {
        private readonly Dictionary<(UserId, IdempotencyKey), (Tank Tank, TankCreationRequestFingerprint Fingerprint)> _tanks = [];
        public User Owner { get; } = Register(tenant);
        public User Other { get; } = Register(tenant);
        public int TankCount => _tanks.Count;

        public Task<UserId?> FindUserIdAsync(ExternalIdentity identity, CancellationToken cancellationToken) =>
            Task.FromResult<UserId?>(new[] { Owner, Other }.SingleOrDefault(user => user.ExternalIdentity == identity)?.Id);

        public Task<User?> LoadAsync(UserId userId, CancellationToken cancellationToken = default) =>
            Task.FromResult(new[] { Owner, Other }.SingleOrDefault(user => user.Id == userId));

        public Task SaveAsync(User user, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task<Tank?> FindOwnedByIdAsync(TankId tankId, UserId ownerUserId, CancellationToken cancellationToken = default) =>
            Task.FromResult(_tanks.Values.Select(entry => entry.Tank)
                .SingleOrDefault(tank => tank.Id == tankId && tank.OwnerUserId == ownerUserId));

        public Task<CreateTankStorageOutcome> CreateAsync(
            Tank tank, IdempotencyKey key, TankCreationRequestFingerprint fingerprint, CancellationToken cancellationToken = default)
        {
            if (_tanks.TryGetValue((tank.OwnerUserId, key), out var previous))
            {
                return Task.FromResult<CreateTankStorageOutcome>(previous.Fingerprint == fingerprint
                    ? new CreateTankStorageOutcome.Replayed(previous.Tank)
                    : new CreateTankStorageOutcome.Conflict());
            }

            _tanks.Add((tank.OwnerUserId, key), (tank, fingerprint));
            return Task.FromResult<CreateTankStorageOutcome>(new CreateTankStorageOutcome.Created(tank));
        }

        private static User Register(string tenant) =>
            User.Register(UserId.New(), new ExternalIdentity(tenant, Guid.NewGuid().ToString("D")), DateTimeOffset.UtcNow);
    }
}