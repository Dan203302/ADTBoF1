using Pr1.MinWebService.Services;

namespace Pr1.MinWebService.Tests;

/// <summary>
/// Юнит-тесты хранилища кроссовок в памяти.
/// </summary>
public sealed class InMemorySneakerRepositoryTests
{
    private readonly InMemorySneakerRepository _repo = new();

    [Fact]
    public void GetAll_EmptyByDefault()
    {
        var items = _repo.GetAll();
        Assert.Empty(items);
    }

    [Fact]
    public void Create_ReturnsItemWithGeneratedId()
    {
        var sneaker = _repo.Create("Air Max 90", "Nike", 12000m, 42);

        Assert.NotEqual(Guid.Empty, sneaker.Id);
        Assert.Equal("Air Max 90", sneaker.Model);
        Assert.Equal("Nike", sneaker.Brand);
        Assert.Equal(12000m, sneaker.Price);
        Assert.Equal(42, sneaker.Size);
    }

    [Fact]
    public void GetById_ReturnsCreatedItem()
    {
        var created = _repo.Create("Superstar", "Adidas", 9000m, 43);
        var found = _repo.GetById(created.Id);

        Assert.NotNull(found);
        Assert.Equal(created.Id, found!.Id);
        Assert.Equal("Superstar", found.Model);
        Assert.Equal("Adidas", found.Brand);
    }

    [Fact]
    public void GetById_ReturnsNullForUnknownId()
    {
        var found = _repo.GetById(Guid.NewGuid());
        Assert.Null(found);
    }

    [Fact]
    public void GetAll_ReturnsAllCreatedItems()
    {
        _repo.Create("Air Force 1", "Nike", 11000m, 41);
        _repo.Create("Old Skool", "Vans", 7000m, 40);

        var items = _repo.GetAll();
        Assert.Equal(2, items.Count);
    }

    [Fact]
    public void GetAll_ReturnsSortedByModel()
    {
        _repo.Create("Old Skool", "Vans", 7000m, 40);
        _repo.Create("Air Force 1", "Nike", 11000m, 42);

        var items = _repo.GetAll().ToList();
        Assert.Equal("Air Force 1", items[0].Model);
        Assert.Equal("Old Skool", items[1].Model);
    }
}
