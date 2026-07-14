using Assignment.Api.Data;
using Assignment.Api.Entities;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Assignment.Tests.Data;

public class DatabaseSeederTests
{
    [Fact]
    public async Task SeedAsync_WhenDatabaseAlreadySeeded_DoesNotDuplicateOrResetData()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;

        await using var dbContext = new AppDbContext(options);
        await DatabaseSeeder.SeedAsync(dbContext);

        var litter = await dbContext.Litters.FindAsync(3);
        var benefit = await dbContext.BreederBenefits.FindAsync(1);
        Assert.NotNull(litter);
        Assert.NotNull(benefit);

        litter.Status = LitterStatus.Published;
        benefit.UsedCount = 1;
        dbContext.AuditLogs.Add(new AuditLog
        {
            EntityId = 3,
            Action = "Published for free",
            CreatedAt = DateTime.UtcNow
        });
        await dbContext.SaveChangesAsync();

        await DatabaseSeeder.SeedAsync(dbContext);

        Assert.Equal(5, await dbContext.Litters.CountAsync());
        Assert.Equal(2, await dbContext.BreederBenefits.CountAsync());
        Assert.Equal(1, await dbContext.AuditLogs.CountAsync());
        Assert.Equal(LitterStatus.Published, (await dbContext.Litters.FindAsync(3))!.Status);
        Assert.Equal(1, (await dbContext.BreederBenefits.FindAsync(1))!.UsedCount);
    }
}
