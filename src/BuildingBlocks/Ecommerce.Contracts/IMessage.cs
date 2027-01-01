namespace Ecommerce.Contracts;

public interface IMessage
{
    Guid MessageId { get; }

    Guid CorrelationId { get; }
}
