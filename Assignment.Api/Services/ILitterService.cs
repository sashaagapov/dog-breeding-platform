using Assignment.Api.Entities;

namespace Assignment.Api.Services;

public interface ILitterService
{
    Task<IReadOnlyList<Litter>> GetLittersAsync(
        int breederId,
        LitterStatus? status,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task PublishAsync(int litterId, int breederId, CancellationToken cancellationToken = default);
}
