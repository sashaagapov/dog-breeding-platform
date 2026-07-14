using Assignment.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace Assignment.Api.Data;

public static class DatabaseSeeder
{
    public static async Task SeedAsync(AppDbContext dbContext, CancellationToken cancellationToken = default)
    {
        await dbContext.Database.EnsureCreatedAsync(cancellationToken);

        if (await dbContext.BreederBenefits.AnyAsync(cancellationToken))
        {
            return;
        }

        var now = DateTime.UtcNow;

        dbContext.BreederBenefits.AddRange(
            new BreederBenefit
            {
                BreederId = 1,
                FreeLimit = 3,
                UsedCount = 0
            },
            new BreederBenefit
            {
                BreederId = 2,
                FreeLimit = 1,
                UsedCount = 1
            });

        dbContext.Litters.AddRange(
            new Litter
            {
                Id = 1,
                BreederId = 1,
                Status = LitterStatus.Draft,
                CreatedAt = now.AddDays(-4)
            },
            new Litter
            {
                Id = 2,
                BreederId = 1,
                Status = LitterStatus.Submitted,
                CreatedAt = now.AddDays(-3)
            },
            new Litter
            {
                Id = 3,
                BreederId = 1,
                Status = LitterStatus.Approved,
                CreatedAt = now.AddDays(-2)
            },
            new Litter
            {
                Id = 4,
                BreederId = 1,
                Status = LitterStatus.Published,
                CreatedAt = now.AddDays(-1)
            },
            new Litter
            {
                Id = 5,
                BreederId = 2,
                Status = LitterStatus.Approved,
                CreatedAt = now
            });

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
