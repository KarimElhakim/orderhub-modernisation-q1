namespace OrderHub.Domain;

public interface IClock
{
    DateTimeOffset UtcNow { get; }
}
