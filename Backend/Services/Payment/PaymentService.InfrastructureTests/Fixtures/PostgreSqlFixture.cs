using Microsoft.EntityFrameworkCore;
using PaymentService.Infrastructure.Persistences;
using Testcontainers.PostgreSql;

namespace PaymentService.InfrastructureTests.Fixtures;
public class PostgreSqlFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres =
        new PostgreSqlBuilder()
            .WithImage("postgres:17-alpine")
            .WithDatabase("payment_test")
            .WithUsername("postgres")
            .WithPassword("postgres")
            .Build();

    public DbContextOptions<PaymentDbContext> DbContextOptions { get; private set; }
        = null!;

    public async Task InitializeAsync()
    {
        // Start PostgreSQL container
        await _postgres.StartAsync();
        await Task.Delay(TimeSpan.FromSeconds(20));

        // Configure EF Core to use PostgreSQL
        DbContextOptions = new DbContextOptionsBuilder<PaymentDbContext>()
            .UseNpgsql(_postgres.GetConnectionString())
            .Options;

        // Create database tables
        await using var context = CreateDbContext();

        await context.Database.EnsureCreatedAsync();
    }

    // This method creates a new DbContext instance.
    public PaymentDbContext CreateDbContext()
    {
        return new PaymentDbContext(DbContextOptions);
    }

    public async Task ResetDatabaseAsync()
    {
        await using var context = CreateDbContext();

        await context.OutboxMessages.ExecuteDeleteAsync();
        await context.Payments.ExecuteDeleteAsync();
    }

    public async Task DisposeAsync()
    {
        await _postgres.DisposeAsync();
    }
}
