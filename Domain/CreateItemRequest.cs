namespace Pr1.MinWebService.Domain;

public sealed record CreateSneakerRequest(string Model, string Brand, decimal Price, double Size);
