using Assignment.Api.Data;
using Assignment.Api.Entities;
using Assignment.Api.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace Assignment.Api.Services;

public class LitterService(AppDbContext dbContext, INotificationService notificationService) : ILitterService
{
    private const int MaxPageSize = 50;

    public async Task<IReadOnlyList<Litter>> GetLittersAsync(
        int breederId,
        LitterStatus? status,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        ValidatePagination(pageNumber, pageSize);

        var query = dbContext.Litters
            .AsNoTracking()
            .Where(litter => litter.BreederId == breederId);

        if (status.HasValue)
        {
            query = query.Where(litter => litter.Status == status.Value);
        }

        return await query
            .OrderByDescending(litter => litter.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
    }

    public async Task PublishAsync(int litterId, int breederId, CancellationToken cancellationToken = default)
    {
        var litter = await dbContext.Litters.FirstOrDefaultAsync(
            currentLitter => currentLitter.Id == litterId,
            cancellationToken);
        if (litter is null)
        {
            throw new NotFoundException("Litter was not found.");
        }

        if (litter.BreederId != breederId)
        {
            throw new ForbiddenException("You can publish only your own litters.");
        }

        if (litter.Status != LitterStatus.Approved)
        {
            throw new DomainException("Only approved litters can be published.");
        }

        var benefit = await dbContext.BreederBenefits.FirstOrDefaultAsync(currentBenefit =>
            currentBenefit.BreederId == breederId,
            cancellationToken);

        if (benefit is null)
        {
            throw new NotFoundException("Breeder benefit was not found.");
        }

        if (benefit.UsedCount >= benefit.FreeLimit)
        {
            AddAuditLog(litter.Id, "Publish attempt failed - limits exceeded");
            await dbContext.SaveChangesAsync(cancellationToken);

            throw new DomainException("Free publication limit has been exceeded.");
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        benefit.UsedCount++;
        litter.Status = LitterStatus.Published;
        AddAuditLog(litter.Id, "Published for free");

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        await notificationService.SendLitterPublishedAsync(breederId, litterId, cancellationToken);
    }

    private static void ValidatePagination(int pageNumber, int pageSize)
    {
        if (pageNumber < 1)
        {
            throw new ValidationException("Page number must be greater than zero.");
        }

        if (pageSize < 1 || pageSize > MaxPageSize)
        {
            throw new ValidationException($"Page size must be between 1 and {MaxPageSize}.");
        }
    }

    private void AddAuditLog(int entityId, string action)
    {
        dbContext.AuditLogs.Add(new AuditLog
        {
            EntityId = entityId,
            Action = action,
            CreatedAt = DateTime.UtcNow
        });
    }
}
