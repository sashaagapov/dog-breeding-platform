namespace Assignment.Api.Services;

public class ConsoleNotificationService : INotificationService
{
    public Task SendLitterPublishedAsync(int breederId, int litterId, CancellationToken cancellationToken = default)
    {
        Console.WriteLine($"Litter {litterId} was published for breeder {breederId}.");

        return Task.CompletedTask;
    }
}
