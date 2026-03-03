using System.Collections.Concurrent;
using Pr1.MinWebService.Domain;

namespace Pr1.MinWebService.Services;

/// <summary>
/// Простое хранилище кроссовок в памяти процесса.
/// </summary>
public sealed class InMemorySneakerRepository : ISneakerRepository
{
    private readonly ConcurrentDictionary<Guid, Sneaker> _sneakers = new();

    public IReadOnlyCollection<Sneaker> GetAll()
        => _sneakers.Values
            .OrderBy(x => x.Model, StringComparer.OrdinalIgnoreCase)
            .ToArray();

    public Sneaker? GetById(Guid id)
        => _sneakers.TryGetValue(id, out var sneaker) ? sneaker : null;

    public Sneaker Create(string model, string brand, decimal price, double size)
    {
        var id = Guid.NewGuid();
        var sneaker = new Sneaker(id, model, brand, price, size);

        _sneakers[id] = sneaker;
        return sneaker;
    }
}
