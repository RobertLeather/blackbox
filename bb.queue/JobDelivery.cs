using bb.domain;

namespace bb.queue;

public sealed class JobDelivery
{
    public required Job Job { get; init; }
    public required ulong DeliveryTag { get; init; }
}
