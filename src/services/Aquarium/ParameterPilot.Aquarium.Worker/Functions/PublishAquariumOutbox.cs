using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using ParameterPilot.Aquarium.Application.Features.Outbox;

namespace ParameterPilot.Aquarium.Worker.Functions;

public sealed class PublishAquariumOutbox(AquariumOutboxRelay relay, ILogger<PublishAquariumOutbox> logger)
{
    [Function(nameof(PublishAquariumOutbox))]
    public async Task RunAsync(
        [TimerTrigger("%AquariumOutboxSchedule%", RunOnStartup = false)] TimerInfo timer,
        CancellationToken cancellationToken)
    {
        var result = await relay.RunAsync(cancellationToken);
        if (result.Deferred != 0 || result.Quarantined != 0 || result.LeaseLost != 0)
        {
            logger.LogWarning(
                "Aquarium outbox tick published {Published}, deferred {Deferred}, quarantined {Quarantined}, lost lease {LeaseLost}.",
                result.Published, result.Deferred, result.Quarantined, result.LeaseLost);
        }
        else if (result.Published != 0)
        {
            logger.LogInformation("Aquarium outbox tick published {Published}.", result.Published);
        }
    }
}