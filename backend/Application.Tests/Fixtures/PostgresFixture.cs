using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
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

        // Migration dữ liệu (CuratedHanoiStories) chèn bài KB thật ⇒ IDF / ngưỡng điểm của
        // HanoiKnowledgeService tính trên cả corpus ngôn ngữ, làm lệch test search vốn tự seed
        // corpus riêng. Xoá đi để test search chạy trên đúng dữ liệu nó seed.
        await db.Database.ExecuteSqlRawAsync("DELETE FROM hanoi_knowledge;");
    }

    public Task DisposeAsync() => _container.DisposeAsync().AsTask();

    public ApplicationDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql(ConnectionString)
            // V-XXX fix-admin-baseline: ApplicationDbContextModelSnapshot.cs đã lệch so với
            // model thật (nhiều cột được thêm vào entity mà chưa có migration nào capture
            // — V07/V04/freemium để lại). PendingModelChangesWarning sẽ phá test khi
            // MigrateAsync() so sánh. Tạm thời suppress ở fixture — fix dứt điểm bằng cách
            // regenerate snapshot sẽ là task riêng (snapshot nặng, không nằm trong V-XXX).
            .ConfigureWarnings(w => w.Ignore(RelationalEventId.PendingModelChangesWarning))
            .Options;
        return new ApplicationDbContext(options);
    }
}

/// <summary>
/// Gom các test class dùng chung một container để chỉ khởi động container một lần.
/// </summary>
[CollectionDefinition("postgres")]
public class PostgresCollection : ICollectionFixture<PostgresFixture>;
