using Assignment.Api.Data;
using Assignment.Api.Entities;
using Assignment.Api.Exceptions;
using Assignment.Api.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace Assignment.Tests.Services;

public class LitterServiceTests
{
    [Fact]
    public async Task PublishAsync_WhenLimitIsAvailable_PublishesLitterAndUsesBenefit()
    {
        await using var testDatabase = await TestDatabase.CreateAsync();
        var notificationService = new TestNotificationService();
        var service = new LitterService(testDatabase.DbContext, notificationService);

        await service.PublishAsync(3, 1);

        var litter = await testDatabase.DbContext.Litters.FindAsync(3);
        var benefit = await testDatabase.DbContext.BreederBenefits.FindAsync(1);
        var auditLog = await testDatabase.DbContext.AuditLogs.SingleAsync();

        Assert.NotNull(litter);
        Assert.NotNull(benefit);
        Assert.Equal(LitterStatus.Published, litter.Status);
        Assert.Equal(1, benefit.UsedCount);
        Assert.Equal("Published for free", auditLog.Action);
        Assert.Equal(3, auditLog.EntityId);
        Assert.Equal(1, notificationService.SentCount);
    }

    [Fact]
    public async Task PublishAsync_WhenBreederDoesNotOwnLitter_ThrowsForbiddenException()
    {
        await using var testDatabase = await TestDatabase.CreateAsync();
        var service = new LitterService(testDatabase.DbContext, new TestNotificationService());

        await Assert.ThrowsAsync<ForbiddenException>(() => service.PublishAsync(3, 2));
    }

    [Fact]
    public async Task PublishAsync_WhenStatusIsNotApproved_ThrowsDomainException()
    {
        await using var testDatabase = await TestDatabase.CreateAsync();
        var service = new LitterService(testDatabase.DbContext, new TestNotificationService());

        await Assert.ThrowsAsync<DomainException>(() => service.PublishAsync(1, 1));
    }

    [Fact]
    public async Task PublishAsync_WhenLimitIsExceeded_DoesNotPublishOrIncrementUsedCount()
    {
        await using var testDatabase = await TestDatabase.CreateAsync();
        var service = new LitterService(testDatabase.DbContext, new TestNotificationService());

        await Assert.ThrowsAsync<DomainException>(() => service.PublishAsync(5, 2));

        var litter = await testDatabase.DbContext.Litters.FindAsync(5);
        var benefit = await testDatabase.DbContext.BreederBenefits.FindAsync(2);

        Assert.NotNull(litter);
        Assert.NotNull(benefit);
        Assert.Equal(LitterStatus.Approved, litter.Status);
        Assert.Equal(1, benefit.UsedCount);
    }

    [Fact]
    public async Task PublishAsync_WhenLimitIsExceeded_AddsFailedAttemptAuditLog()
    {
        await using var testDatabase = await TestDatabase.CreateAsync();
        var service = new LitterService(testDatabase.DbContext, new TestNotificationService());

        await Assert.ThrowsAsync<DomainException>(() => service.PublishAsync(5, 2));

        var auditLog = await testDatabase.DbContext.AuditLogs.SingleAsync();

        Assert.Equal(5, auditLog.EntityId);
        Assert.Equal("Publish attempt failed - limits exceeded", auditLog.Action);
    }

    [Fact]
    public async Task GetLittersAsync_ReturnsOnlyCurrentBreederLitters()
    {
        await using var testDatabase = await TestDatabase.CreateAsync();
        var service = new LitterService(testDatabase.DbContext, new TestNotificationService());

        var litters = await service.GetLittersAsync(1, null, 1, 10);

        Assert.Equal(4, litters.Count);
        Assert.All(litters, litter => Assert.Equal(1, litter.BreederId));
    }

    [Fact]
    public async Task GetLittersAsync_WhenStatusIsProvided_FiltersByStatus()
    {
        await using var testDatabase = await TestDatabase.CreateAsync();
        var service = new LitterService(testDatabase.DbContext, new TestNotificationService());

        var litters = await service.GetLittersAsync(1, LitterStatus.Approved, 1, 10);

        Assert.Single(litters);
        Assert.Equal(3, litters[0].Id);
        Assert.Equal(LitterStatus.Approved, litters[0].Status);
    }

    [Fact]
    public async Task GetLittersAsync_AppliesPagination()
    {
        await using var testDatabase = await TestDatabase.CreateAsync();
        var service = new LitterService(testDatabase.DbContext, new TestNotificationService());

        var firstPage = await service.GetLittersAsync(1, null, 1, 2);
        var secondPage = await service.GetLittersAsync(1, null, 2, 2);

        Assert.Equal([4, 3], firstPage.Select(litter => litter.Id));
        Assert.Equal([2, 1], secondPage.Select(litter => litter.Id));
    }

    [Fact]
    public async Task PublishAsync_WhenLimitIsExceeded_PreservesStateAndSavesFailedAttemptAuditLog()
    {
        await using var testDatabase = await TestDatabase.CreateAsync();
        var notificationService = new Mock<INotificationService>();
        var service = new LitterService(testDatabase.DbContext, notificationService.Object);

        await Assert.ThrowsAsync<DomainException>(() => service.PublishAsync(5, 2));

        var litter = await testDatabase.DbContext.Litters.FindAsync(5);
        var benefit = await testDatabase.DbContext.BreederBenefits.FindAsync(2);
        var auditLog = await testDatabase.DbContext.AuditLogs.SingleAsync();

        Assert.NotNull(litter);
        Assert.NotNull(benefit);
        Assert.Equal(LitterStatus.Approved, litter.Status);
        Assert.Equal(1, benefit.UsedCount);
        Assert.Equal(5, auditLog.EntityId);
        Assert.Equal("Publish attempt failed - limits exceeded", auditLog.Action);
    }

    [Fact]
    public async Task PublishAsync_WhenLimitIsAvailable_PublishesLitterAndUsesBenefit_CallsNotificationExactlyOnce()
    {
        await using var testDatabase = await TestDatabase.CreateAsync();
        var notificationService = new Mock<INotificationService>();
        var service = new LitterService(testDatabase.DbContext, notificationService.Object);

        await service.PublishAsync(3, 1);

        notificationService.Verify(
            service => service.SendLitterPublishedAsync(1, 3, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task PublishAsync_WhenDomainExceptionIsThrown_DoesNotSendNotification()
    {
        await using var testDatabase = await TestDatabase.CreateAsync();
        var notificationService = new Mock<INotificationService>();
        var service = new LitterService(testDatabase.DbContext, notificationService.Object);

        await Assert.ThrowsAsync<DomainException>(() => service.PublishAsync(1, 1));

        notificationService.Verify(
            service => service.SendLitterPublishedAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    private sealed class TestNotificationService : INotificationService
    {
        public int SentCount { get; private set; }

        public Task SendLitterPublishedAsync(int breederId, int litterId, CancellationToken cancellationToken = default)
        {
            SentCount++;

            return Task.CompletedTask;
        }
    }

    private sealed class TestDatabase : IAsyncDisposable
    {
        private TestDatabase(SqliteConnection connection, AppDbContext dbContext)
        {
            Connection = connection;
            DbContext = dbContext;
        }

        public SqliteConnection Connection { get; }

        public AppDbContext DbContext { get; }

        public static async Task<TestDatabase> CreateAsync()
        {
            var connection = new SqliteConnection("Data Source=:memory:");
            await connection.OpenAsync();

            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite(connection)
                .Options;

            var dbContext = new AppDbContext(options);
            await dbContext.Database.EnsureCreatedAsync();
            await SeedAsync(dbContext);

            return new TestDatabase(connection, dbContext);
        }

        public async ValueTask DisposeAsync()
        {
            await DbContext.DisposeAsync();
            await Connection.DisposeAsync();
        }

        private static async Task SeedAsync(AppDbContext dbContext)
        {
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

            await dbContext.SaveChangesAsync();
        }
    }
}
