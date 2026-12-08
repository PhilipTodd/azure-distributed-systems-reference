using System.Text.Json;
using Azure.Messaging.ServiceBus;
using ParameterPilot.Aquarium.Application.Features.Outbox;
using ParameterPilot.Aquarium.Worker;
using Xunit;

namespace ParameterPilot.Aquarium.Worker.Tests;

public sealed class ServiceBusPublisherTests
{
    [Theory]
    [InlineData("TankCreated", "TankCreated.v1", "com.parameterpilot.tank.created.v1", 1)]
    [InlineData("TankParameterDefinitionsUpdated", "TankParameterDefinitionsUpdated.v1",
        "com.parameterpilot.tank.parameter-definitions.updated.v1", 9)]
    public async Task SendsMinimalVersionedEventWithStableId(string type, string label, string wireType, int revision)
    {
        var sender = new RecordingSender();
        var publisher = new ServiceBusOutboxPublisher(sender);
        var tankId = Guid.NewGuid();
        var lease = CreateLease(type, tankId, revision);
        Assert.Equal(OutboxPublishStatus.Published, (await publisher.PublishAsync(lease, default)).Status);
        Assert.Equal(OutboxPublishStatus.Published,
            (await publisher.PublishAsync(lease with { LeaseId = Guid.NewGuid(), AttemptCount = 2 }, default)).Status);

        Assert.Equal(2, sender.Messages.Count);
        var message = sender.Messages[0];
        Assert.Equal(lease.Id.ToString("D"), message.MessageId);
        Assert.Equal(message.MessageId, sender.Messages[1].MessageId);
        Assert.Equal(message.Body.ToString(), sender.Messages[1].Body.ToString());
        Assert.Equal(label, message.Subject);
        Assert.Equal("application/cloudevents+json", message.ContentType);

        using var json = JsonDocument.Parse(message.Body.ToMemory());
        var body = json.RootElement;
        Assert.Equal("1.0", body.GetProperty("specversion").GetString());
        Assert.Equal(message.MessageId, body.GetProperty("id").GetString());
        Assert.Equal("/parameter-pilot/aquarium", body.GetProperty("source").GetString());
        Assert.Equal(wireType, body.GetProperty("type").GetString());
        Assert.Equal($"tanks/{tankId:D}", body.GetProperty("subject").GetString());
        Assert.EndsWith("Z", body.GetProperty("time").GetString());
        var data = body.GetProperty("data");
        Assert.Equal(2, data.EnumerateObject().Count());
        Assert.Equal(tankId, data.GetProperty("tankId").GetGuid());
        Assert.Equal(revision, data.GetProperty("revision").GetInt32());
        Assert.DoesNotContain("private-fixture", message.Body.ToString(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Unknown", "{}", "unsupported-event-type")]
    [InlineData("TankCreated", "invalid-json", "invalid-event-payload")]
    [InlineData("TankParameterDefinitionsUpdated", "{\"TankId\":{}}", "invalid-event-payload")]
    public async Task QuarantinesUnsupportedAndMalformedRows(string type, string payload, string reason)
    {
        var sender = new RecordingSender();
        var result = await new ServiceBusOutboxPublisher(sender).PublishAsync(
            CreateLease(type, Guid.NewGuid(), 1) with { Payload = payload }, default);
        Assert.Equal(new OutboxPublishResult(OutboxPublishStatus.Quarantine, reason), result);
        Assert.Empty(sender.Messages);
    }

    [Theory]
    [InlineData(ServiceBusFailureReason.ServiceTimeout, OutboxPublishStatus.Retry)]
    [InlineData(ServiceBusFailureReason.MessagingEntityNotFound, OutboxPublishStatus.Retry)]
    [InlineData(ServiceBusFailureReason.MessageSizeExceeded, OutboxPublishStatus.Quarantine)]
    public async Task BrokerFailuresHaveRecoverableOrQuarantineOutcomes(
        ServiceBusFailureReason reason, OutboxPublishStatus status)
    {
        var sender = new RecordingSender
        {
            Failure = new ServiceBusException("Private broker detail", reason)
        };
        var result = await new ServiceBusOutboxPublisher(sender).PublishAsync(
            CreateLease("TankCreated", Guid.NewGuid(), 1), default);

        Assert.Equal(status, result.Status);
        Assert.DoesNotContain("Private", result.Reason, StringComparison.Ordinal);
    }

    internal static OutboxLease CreateLease(string type, Guid tankId, int revision) =>
        new(Guid.NewGuid(), Guid.NewGuid(), type,
            JsonSerializer.Serialize(new { TankId = new { Value = tankId }, Revision = revision, Name = "private-fixture" }),
            new DateTimeOffset(2026, 12, 8, 0, 0, 0, TimeSpan.Zero), 1);

    internal sealed class RecordingSender : ServiceBusSender
    {
        public List<ServiceBusMessage> Messages { get; } = [];
        public Exception? Failure { get; set; }

        public override Task SendMessageAsync(ServiceBusMessage message, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (Failure is not null)
            {
                throw Failure;
            }

            Messages.Add(message);
            return Task.CompletedTask;
        }
    }
}