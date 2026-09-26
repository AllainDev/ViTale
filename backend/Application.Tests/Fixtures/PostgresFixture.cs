using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;

namespace Application.Tests.Fixtures;

/// <summary>
/// Khởi động một container PostgreSQL riêng cho mỗi lần chạy test.
/// Mỗi collection dùng chung một container (tốn ~5 giây khởi động),
/// nhưng hoàn toàn tách biệt với DB dev của lập trình viên và với CI.
/// </summary>
public class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder()
        .WithImage("postgis/postgis:16-3.4-alpine")   // khớp docker-compose
        .WithDatabase("vitale_test")
        .WithUsername("postgres")
        .WithPassword("test_only_password")
        .WithCleanUp(true)
        .Build();

    public string ConnectionString => _container.GetConnectionString();

    public async Task InitializeAsync()
    {
        await _container.StartAsync();

        // Dựng schema bằng chính migration của dự án — test chạy trên
        // đúng schema mà production sẽ có.
        await using var db = CreateDbContext();
        await db.Database.MigrateAsync();
    }

    public Task DisposeAsync() => _container.DisposeAsync().AsTask();

    public ApplicationDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql(ConnectionString)
            .Options;
        return new ApplicationDbContext(options);
    }
}

/// <summary>
/// Gom các test class dùng chung một container để chỉ khởi động container một lần.
/// </summary>
[CollectionDefinition("postgres")]
public class PostgresCollection : ICollectionFixture<PostgresFixture>;
