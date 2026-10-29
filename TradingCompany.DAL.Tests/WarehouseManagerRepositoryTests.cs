using TradingCompany.DTO.Models;
using TradingCompany.DAL.Repositories;

namespace TradingCompany.DAL.Tests;

[TestFixture]
public sealed class WarehouseManagerRepositoryTests : RepositoryTestBase
{
    [Test]
    public void CreateReadUpdateDelete_Works()
    {
        var repository = new WarehouseManagerRepository(ConnectionFactory);
        var suffix = NewSuffix();

        Assert.That(repository.GetAll().Count >= 20, Is.True);

        var id = repository.Create(new WarehouseManager
        {
            Username = $"manager_test_{suffix}",
            PasswordHash = "test-password-hash",
            FullName = "Repository Manager",
            Email = $"manager_test_{suffix}@trading.local",
            CreatedAt = DateTime.UtcNow
        });

        var created = repository.GetById(id)!;
        Assert.That(created, Is.Not.Null);
        Assert.That(created.Username, Is.EqualTo($"manager_test_{suffix}"));
        Assert.That(repository.GetByUsername(created.Username), Is.Not.Null);

        created.FullName = "Updated Repository Manager";
        Assert.That(repository.Update(created), Is.True);
        Assert.That(repository.GetById(id)!.FullName, Is.EqualTo("Updated Repository Manager"));

        Assert.That(repository.Delete(id), Is.True);
        Assert.That(repository.GetById(id), Is.Null);
    }

    [Test]
    public void MissingRecord_ReadUpdateDelete_ReturnExpectedResults()
    {
        var repository = new WarehouseManagerRepository(ConnectionFactory);
        const int missingId = int.MaxValue;

        Assert.That(repository.GetById(missingId), Is.Null);
        Assert.That(repository.Update(new WarehouseManager { Id = missingId }), Is.False);
        Assert.That(repository.Delete(missingId), Is.False);
    }
}
