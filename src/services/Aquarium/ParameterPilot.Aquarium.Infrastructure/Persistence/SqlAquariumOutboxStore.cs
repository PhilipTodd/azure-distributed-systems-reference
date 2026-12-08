using System.Data;
using System.Data.Common;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using ParameterPilot.Aquarium.Application.Features.Outbox;

namespace ParameterPilot.Aquarium.Infrastructure.Persistence;

internal sealed class SqlAquariumOutboxStore(AquariumDbContext db) : IAquariumOutboxStore
{
    public async Task<OutboxLease?> ClaimAsync(TimeSpan leaseDuration, CancellationToken cancellationToken)
    {
        var leaseId = Guid.NewGuid();
        await db.Database.OpenConnectionAsync(cancellationToken);
        try
        {
            await using var command = CreateCommand("[Aquarium].[ClaimOutboxMessage]");
            command.Parameters.Add(new SqlParameter("@leaseId", SqlDbType.UniqueIdentifier) { Value = leaseId });
            command.Parameters.Add(new SqlParameter("@leaseSeconds", SqlDbType.Int) { Value = (int)leaseDuration.TotalSeconds });
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            return await reader.ReadAsync(cancellationToken)
                ? new OutboxLease(reader.GetGuid(0), leaseId, reader.GetString(1), reader.GetString(2),
                    reader.GetFieldValue<DateTimeOffset>(3), reader.GetInt32(4))
                : null;
        }
        finally
        {
            await db.Database.CloseConnectionAsync();
        }
    }

    public async Task<bool> FinishAsync(
        OutboxLease lease, OutboxPublishResult result, TimeSpan retryDelay, CancellationToken cancellationToken)
    {
        await db.Database.OpenConnectionAsync(cancellationToken);
        try
        {
            await using var command = CreateCommand("[Aquarium].[FinishOutboxMessage]");
            command.Parameters.Add(new SqlParameter("@id", SqlDbType.UniqueIdentifier) { Value = lease.Id });
            command.Parameters.Add(new SqlParameter("@leaseId", SqlDbType.UniqueIdentifier) { Value = lease.LeaseId });
            command.Parameters.Add(new SqlParameter("@published", SqlDbType.Bit)
                { Value = result.Status == OutboxPublishStatus.Published });
            command.Parameters.Add(new SqlParameter("@quarantined", SqlDbType.Bit)
                { Value = result.Status == OutboxPublishStatus.Quarantine });
            command.Parameters.Add(new SqlParameter("@delaySeconds", SqlDbType.Int)
                { Value = result.Status == OutboxPublishStatus.Retry ? (int)retryDelay.TotalSeconds : DBNull.Value });
            command.Parameters.Add(new SqlParameter("@failureCode", SqlDbType.NVarChar, 80)
                { Value = (object?)result.Reason ?? DBNull.Value });
            return (int)(await command.ExecuteScalarAsync(cancellationToken) ?? 0) == 1;
        }
        finally
        {
            await db.Database.CloseConnectionAsync();
        }
    }

    private DbCommand CreateCommand(string procedure)
    {
        var command = db.Database.GetDbConnection().CreateCommand();
        command.CommandText = procedure;
        command.CommandType = CommandType.StoredProcedure;
        return command;
    }
}