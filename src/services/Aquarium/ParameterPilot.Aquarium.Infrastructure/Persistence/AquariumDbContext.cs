using Microsoft.EntityFrameworkCore;
using ParameterPilot.Aquarium.Domain.Tanks;
using ParameterPilot.Aquarium.Domain.Users;

namespace ParameterPilot.Aquarium.Infrastructure.Persistence;

public sealed class AquariumDbContext(DbContextOptions<AquariumDbContext> options) : DbContext(options)
{
    public const string Schema = "Aquarium";

    protected override void ConfigureConventions(ModelConfigurationBuilder configuration)
    {
        configuration.Properties<UserId>().HaveConversion<UserIdConverter>();
        configuration.Properties<TankId>().HaveConversion<TankIdConverter>();
    }

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.HasDefaultSchema(Schema);
        model.Entity<User>(user =>
        {
            user.ToTable("Users");
            user.HasKey(x => x.Id);
            user.Property(x => x.Id).ValueGeneratedNever();
            user.Property(x => x.Revision).IsConcurrencyToken();
            user.Ignore(x => x.DomainEvents);
            user.Ignore(x => x.IsProfileComplete);
            user.OwnsOne(x => x.ExternalIdentity, identity =>
            {
                identity.Property(x => x.TenantId).HasColumnName("TenantId").HasMaxLength(64);
                identity.Property(x => x.ObjectId).HasColumnName("ObjectId").HasMaxLength(64);
                identity.HasIndex(x => new { x.TenantId, x.ObjectId }).IsUnique();
            });
            user.Navigation(x => x.ExternalIdentity).IsRequired();
        });

        model.Entity<Tank>(tank =>
        {
            tank.ToTable("Tanks");
            tank.HasKey(x => x.Id);
            tank.Property(x => x.Id).ValueGeneratedNever();
            tank.Property(x => x.Revision).IsConcurrencyToken();
            tank.HasOne<User>().WithMany().HasForeignKey(x => x.OwnerUserId).OnDelete(DeleteBehavior.Restrict);
            tank.Ignore(x => x.DomainEvents);
            tank.HasMany(x => x.ParameterSelections).WithOne().HasForeignKey(x => x.TankId);
            tank.Navigation(x => x.ParameterSelections).HasField("_parameterSelections");
            tank.OwnsOne(x => x.Name,
                name => name.Property(x => x.Value).HasColumnName("Name").HasMaxLength(TankName.MaxLength * 2));
            tank.Navigation(x => x.Name).IsRequired();
            tank.OwnsOne(x => x.TimeZone,
                zone => zone.Property(x => x.IanaId).HasColumnName("TimeZone").HasMaxLength(100));
            tank.Navigation(x => x.TimeZone).IsRequired();
            tank.OwnsOne(x => x.EstimatedVolume, volume =>
            {
                volume.Property(x => x.Amount).HasColumnName("VolumeAmount").HasPrecision(13, 6);
                volume.Property(x => x.Unit).HasColumnName("VolumeUnit");
            });
            tank.HasMany(x => x.AccessGrants).WithOne().HasForeignKey(x => x.TankId);
            tank.Navigation(x => x.AccessGrants).HasField("_accessGrants");
        });

        model.Entity<DefinitionRecord>(definition =>
        {
            definition.ToTable("ParameterDefinitions");
            definition.HasKey(x => x.Id);
            definition.Property(x => x.Id).ValueGeneratedNever();
        });

        model.Entity<DefinitionRevisionRecord>(revision =>
        {
            revision.ToTable("ParameterDefinitionRevisions");
            revision.HasKey(x => new { x.DefinitionId, x.Revision });
            revision.HasOne<DefinitionRecord>().WithMany().HasForeignKey(x => x.DefinitionId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        model.Entity<TankParameterSelection>(selection =>
        {
            selection.ToTable("TankParameterSelections");
            selection.HasKey(x => new { x.TankId, x.ParameterDefinitionId });
            selection.HasOne<DefinitionRecord>().WithMany().HasForeignKey(x => x.ParameterDefinitionId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        model.Entity<TankAccess>(access =>
        {
            access.ToTable("TankAccess");
            access.HasKey(x => new { x.TankId, x.UserId });
            access.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        });

        model.Entity<TankCreationRecord>(record =>
        {
            record.ToTable("TankCreationRequests");
            record.HasKey(x => new { x.OwnerId, x.Key });
            record.Property(x => x.Key).HasMaxLength(256);
            record.HasOne<Tank>().WithOne().HasForeignKey<TankCreationRecord>(x => x.TankId);
        });

        model.Entity<OutboxMessage>(message =>
        {
            message.ToTable("Outbox");
            message.HasKey(x => x.Id);
            message.Property(x => x.Id).ValueGeneratedNever();
            message.Property(x => x.Type).HasMaxLength(100);
            message.Property(x => x.AttemptCount).HasDefaultValue(0).ValueGeneratedNever();
            message.Property(x => x.LastFailureCode).HasMaxLength(80);
            message.HasIndex(x => new { x.OccurredAtUtc, x.Id })
                .HasFilter("[PublishedAtUtc] IS NULL AND [QuarantinedAtUtc] IS NULL")
                .IncludeProperties(x => new { x.PublishedAtUtc, x.QuarantinedAtUtc, x.NextAttemptAtUtc, x.LeaseUntilUtc });
        });
    }

    internal static void ConfigureSqlServer(DbContextOptionsBuilder options, string connectionString) =>
        options.UseSqlServer(connectionString,
            sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", Schema));
}