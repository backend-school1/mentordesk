using MentorDesk.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MentorDesk.Tests.Infrastructure;

public sealed class MigrationsTests
{
    // Без миграции приложение падает при старте на Database.MigrateAsync().
    // К базе тест не подключается: модель сравнивается со снапшотом миграций.
    [Fact]
    public void Model_HasNoPendingChanges()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql("Host=localhost;Database=unused")
            .Options;

        using var db = new AppDbContext(options);

        Assert.False(
            db.Database.HasPendingModelChanges(),
            "Модель изменилась, а миграции нет. Выполни dotnet ef migrations add.");
    }
}
