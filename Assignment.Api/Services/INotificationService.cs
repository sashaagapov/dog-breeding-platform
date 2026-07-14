namespace Assignment.Api.Services;

public interface INotificationService
{
    Task SendLitterPublishedAsync(int breederId, int litterId, CancellationToken cancellationToken = default);
}
