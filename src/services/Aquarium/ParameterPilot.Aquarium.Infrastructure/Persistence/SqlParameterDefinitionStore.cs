using System.Data;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using ParameterPilot.Aquarium.Application.Features.ParameterDefinitions;
using ParameterPilot.Aquarium.Domain.Tanks;
using ParameterPilot.Aquarium.Domain.Users;

namespace ParameterPilot.Aquarium.Infrastructure.Persistence;

internal sealed record DefinitionRecord(Guid Id, bool IsActive);
internal sealed record DefinitionRevisionRecord(Guid DefinitionId, int Revision, string RulesJson);

internal sealed class SqlParameterDefinitionStore(AquariumDbContext db) : IParameterDefinitionStore
{
    private static readonly JsonSerializerOptions RuleJson = new(JsonSerializerOptions.Web);

    public async Task<TankDefinitionSnapshot?> ReadSelectionAsync(
        TankId tankId, UserId owner, CancellationToken cancellationToken)
    {
        // One SQL transaction keeps eligibility, selections and current revisions at the same consistency point.
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var tank = await OwnedTank(tankId, owner).AsNoTracking().SingleOrDefaultAsync(cancellationToken);
        if (tank is null)
        {
            return null;
        }

        var profileCompleted = await db.Set<User>().AnyAsync(
            user => user.Id == owner && user.MeasurementPreference != null, cancellationToken);
        var ids = tank.ParameterSelections.Select(selection => selection.ParameterDefinitionId).ToArray();
        var current = await ReadCurrentAsync(ids, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new TankDefinitionSnapshot(profileCompleted, new TankDefinitionList(tank.Revision, current));
    }

    public Task<Tank?> LoadOwnedTankAsync(TankId tankId, UserId owner, CancellationToken cancellationToken) =>
        OwnedTank(tankId, owner).SingleOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<ParameterDefinition>> ReadCurrentAsync(
        Guid[] ids, CancellationToken cancellationToken)
    {
        if (ids.Length == 0)
        {
            return [];
        }

        var revisions = db.Set<DefinitionRevisionRecord>();
        var rows = await (from definition in db.Set<DefinitionRecord>()
                          join revision in revisions on definition.Id equals revision.DefinitionId
                          where definition.IsActive && ids.Contains(definition.Id)
                          where revision.Revision == revisions.Where(other => other.DefinitionId == definition.Id)
                              .Max(other => other.Revision)
                          orderby definition.Id
                          select revision).ToListAsync(cancellationToken);

        return rows.Select(row =>
        {
            ParameterDefinition? definition;
            try
            {
                definition = JsonSerializer.Deserialize<ParameterDefinition>(row.RulesJson, RuleJson);
            }
            catch (JsonException)
            {
                throw new ParameterDefinitionDataUnavailableException();
            }
            if (definition?.ParameterDefinitionId != row.DefinitionId || definition.DefinitionRevision != row.Revision ||
                definition.AllowedUnits is not { Count: > 0 } || definition.Qualifiers is not { Count: > 0 })
            {
                throw new ParameterDefinitionDataUnavailableException();
            }

            return definition;
        }).ToArray();
    }

    public async Task<bool> SaveSelectionAsync(Tank tank, CancellationToken cancellationToken)
    {
        var updated = tank.DomainEvents.OfType<TankParameterDefinitionsUpdated>().Single();
        db.Add(new OutboxMessage(Guid.NewGuid(), nameof(TankParameterDefinitionsUpdated),
            JsonSerializer.Serialize(updated), updated.OccurredAtUtc));
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }

        tank.ClearDomainEvents();
        return true;
    }

    private IQueryable<Tank> OwnedTank(TankId tankId, UserId owner) =>
        db.Set<Tank>().Where(tank => tank.Id == tankId && tank.OwnerUserId == owner)
            .Include(tank => tank.ParameterSelections);
}