namespace ParameterPilot.Aquarium.Application.Features.Outbox;

public sealed record OutboxLease(
    Guid Id, Guid LeaseId, string Type, string Payload, DateTimeOffset OccurredAtUtc, int AttemptCount);

public enum OutboxPublishStatus { Published, Retry, Quarantine }

public sealed record OutboxPublishResult(OutboxPublishStatus Status, string? Reason = null);

public interface IAquariumOutboxStore
{
    Task<OutboxLease?> ClaimAsync(TimeSpan leaseDuration, CancellationToken cancellationToken);
    Task<bool> FinishAsync(
        OutboxLease lease, OutboxPublishResult result, TimeSpan retryDelay, CancellationToken cancellationToken);
}

public interface IAquariumOutboxPublisher
{
    Task<OutboxPublishResult> PublishAsync(OutboxLease lease, CancellationToken cancellationToken);
}

public sealed record OutboxRelayResult(int Published, int Deferred, int Quarantined, int LeaseLost);

public sealed class AquariumOutboxRelay(IAquariumOutboxStore store, IAquariumOutboxPublisher publisher)
{
    private static readonly TimeSpan LeaseDuration = TimeSpan.FromMinutes(2);
    private static readonly TimeSpan SendTimeout = TimeSpan.FromSeconds(20);
    private const int BatchSize = 10;

    public async Task<OutboxRelayResult> RunAsync(CancellationToken cancellationToken)
    {
        int published = 0, deferred = 0, quarantined = 0, leaseLost = 0;
        for (var index = 0; index < BatchSize; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var lease = await store.ClaimAsync(LeaseDuration, cancellationToken);
            if (lease is null)
            {
                break;
            }

            OutboxPublishResult result;
            using var sendDeadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            sendDeadline.CancelAfter(SendTimeout);
            try
            {
                result = await publisher.PublishAsync(lease, sendDeadline.Token);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested && sendDeadline.IsCancellationRequested)
            {
                result = new OutboxPublishResult(OutboxPublishStatus.Retry, "broker-timeout");
            }

            var delay = result.Status == OutboxPublishStatus.Retry
                ? RetryDelay(lease.AttemptCount)
                : TimeSpan.Zero;
            if (!await store.FinishAsync(lease, result, delay, cancellationToken))
            {
                leaseLost++;
                continue;
            }

            switch (result.Status)
            {
                case OutboxPublishStatus.Published: published++; break;
                case OutboxPublishStatus.Retry: deferred++; break;
                case OutboxPublishStatus.Quarantine: quarantined++; break;
            }
        }

        return new OutboxRelayResult(published, deferred, quarantined, leaseLost);
    }

    private static TimeSpan RetryDelay(int attempts)
    {
        var seconds = Math.Min(750, 15 * (1 << Math.Clamp(attempts - 1, 0, 6)));
        return TimeSpan.FromSeconds(seconds + Random.Shared.Next(seconds / 5));
    }
}