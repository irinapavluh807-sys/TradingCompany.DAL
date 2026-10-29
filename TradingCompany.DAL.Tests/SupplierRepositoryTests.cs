using TradingCompany.DTO.Models;
using TradingCompany.DAL.Repositories;

namespace TradingCompany.DAL.Tests;

[TestFixture]
public sealed class SupplierRepositoryTests : RepositoryTestBase
{
    [Test]
    public void CreateReadUpdateDelete_Works()
    {
        var repository = new SupplierRepository(ConnectionFactory);
        var suffix = NewSuffix();

        Assert.That(repository.GetAll().Count >= 20, Is.True);

        var id = repository.Create(new Supplier
        {
            Name = $"Repository Supplier {suffix}",
            ContactName = "Repository Contact",
            Phone = "+380501234567",
            Email = $"supplier_test_{suffix}@trading.local",
            Address = "1 Test Street",
            IsActive = true
        });

        var created = repository.GetById(id)!;
        Assert.That(created, Is.Not.Null);
        Assert.That(created.Name, Is.EqualTo($"Repository Supplier {suffix}"));

        created.Phone = "+380509999999";
        created.IsActive = false;
        Assert.That(repository.Update(created), Is.True);

        var updated = repository.GetById(id)!;
        Assert.That(updated.Phone, Is.EqualTo("+380509999999"));
        Assert.That(updated.IsActive, Is.False);

        Assert.That(repository.Delete(id), Is.True);
        Assert.That(repository.GetById(id), Is.Null);
    }

    [Test]
    public void MissingRecord_ReadUpdateDelete_ReturnExpectedResults()
    {
        var repository = new SupplierRepository(ConnectionFactory);
        const int missingId = int.MaxValue;

        Assert.That(repository.GetById(missingId), Is.Null);
        Assert.That(repository.Update(new Supplier { Id = missingId }), Is.False);
        Assert.That(repository.Delete(missingId), Is.False);
    }
}
