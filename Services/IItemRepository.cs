using Pr1.MinWebService.Domain;

namespace Pr1.MinWebService.Services;

public interface ISneakerRepository
{
    IReadOnlyCollection<Sneaker> GetAll();

    Sneaker? GetById(Guid id);

    Sneaker Create(string model, string brand, decimal price, double size);
}
