using System.Text.Json;
using Azure.Messaging.ServiceBus;
using ParameterPilot.Aquarium.Application.Features.Outbox;

namespace ParameterPilot.Aquarium.Worker;

public sealed class ServiceBusOutboxPublisher(ServiceBusSender sender) : IAquariumOutboxPublisher
{
    public async Task<OutboxPublishResult> PublishAsync(OutboxLease lease, CancellationToken cancellationToken)
    {
        var names = lease.Type switch
        {
            "TankCreated" => (Label: "TankCreated.v1", Type: "com.parameterpilot.tank.created.v1"),
            "TankParameterDefinitionsUpdated" => (Label: "TankParameterDefinitionsUpdated.v1",
                Type: "com.parameterpilot.tank.parameter-definitions.updated.v1"),
            _ => default
        };
        if (names.Label is null)
        {
            return new(OutboxPublishStatus.Quarantine, "unsupported-event-type");
        }

        Guid tankId;
        int revision;
        try
        {
            using var document = JsonDocument.Parse(lease.Payload);
            var payload = document.RootElement;
            tankId = payload.GetProperty("TankId").GetProperty("Value").GetGuid();
            revision = lease.Type == "TankCreated" ? 1 : payload.GetProperty("Revision").GetInt32();
            if (tankId == Guid.Empty || revision < 1)
            {
                return new(OutboxPublishStatus.Quarantine, "invalid-event-payload");
            }
        }
        catch (Exception error) when (error is JsonException or KeyNotFoundException or InvalidOperationException or FormatException)
        {
            return new(OutboxPublishStatus.Quarantine, "invalid-event-payload");
        }

        var id = lease.Id.ToString("D");
        var envelope = new
        {
            specversion = "1.0",
            id,
            source = "/parameter-pilot/aquarium",
            type = names.Type,
            subject = $"tanks/{tankId:D}",
            time = lease.OccurredAtUtc.UtcDateTime,
            datacontenttype = "application/json",
            data = new { tankId, revision }
        };
        var message = new ServiceBusMessage(BinaryData.FromObjectAsJson(envelope))
        {
            MessageId = id,
            Subject = names.Label,
            ContentType = "application/cloudevents+json"
        };

        try
        {
            await sender.SendMessageAsync(message, cancellationToken);
            return new(OutboxPublishStatus.Published);
        }
        catch (ServiceBusException error) when (error.Reason == ServiceBusFailureReason.MessageSizeExceeded)
        {
            return new(OutboxPublishStatus.Quarantine, "broker-message-too-large");
        }
        catch (Exception error) when (error is ServiceBusException or Azure.Identity.AuthenticationFailedException or UnauthorizedAccessException)
        {
            // Configuration and access failures are recoverable without discarding event data.
            return new(OutboxPublishStatus.Retry, "broker-send-failed");
        }
    }
}