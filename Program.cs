using Microsoft.AspNetCore.Http.Json;
using System.Text.Json.Serialization;
using Pr1.MinWebService.Domain;
using Pr1.MinWebService.Errors;
using Pr1.MinWebService.Middlewares;
using Pr1.MinWebService.Services;

var builder = WebApplication.CreateBuilder(args);

// Настройка сериализации, чтобы ответы были компактнее
builder.Services.Configure<JsonOptions>(options =>
{
    options.SerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
});

builder.Services.AddSingleton<ISneakerRepository, InMemorySneakerRepository>();

var app = builder.Build();

// Конвейер обработки запросов
app.UseMiddleware<RequestIdMiddleware>();
app.UseMiddleware<ErrorHandlingMiddleware>();
app.UseMiddleware<TimingAndLogMiddleware>();

// Точка доступа для чтения списка кроссовок
app.MapGet("/api/sneakers", (ISneakerRepository repo) =>
{
    return Results.Ok(repo.GetAll());
});

// Точка доступа для чтения кроссовки по идентификатору
app.MapGet("/api/sneakers/{id:guid}", (Guid id, ISneakerRepository repo) =>
{
    var sneaker = repo.GetById(id);
    if (sneaker is null)
        throw new NotFoundException("Кроссовки не найдены");

    return Results.Ok(sneaker);
});

// Точка доступа для создания кроссовки
app.MapPost("/api/sneakers", (HttpContext ctx, CreateSneakerRequest request, ISneakerRepository repo) =>
{
    // Правило 1: название модели не пустое
    if (string.IsNullOrWhiteSpace(request.Model))
        throw new ValidationException("Поле model не должно быть пустым");

    // Правило 2: длина названия модели не более 200 символов
    if (request.Model.Trim().Length > 200)
        throw new ValidationException("Поле model не должно превышать 200 символов");

    // Правило 3: бренд не пустой
    if (string.IsNullOrWhiteSpace(request.Brand))
        throw new ValidationException("Поле brand не должно быть пустым");

    // Правило 4: длина бренда не более 100 символов
    if (request.Brand.Trim().Length > 100)
        throw new ValidationException("Поле brand не должно превышать 100 символов");

    // Правило 5: цена положительная
    if (request.Price <= 0)
        throw new ValidationException("Поле price должно быть положительным числом");

    // Правило 6: размер в допустимом диапазоне (35–50)
    if (request.Size < 35 || request.Size > 50)
        throw new ValidationException("Поле size должно быть в диапазоне от 35 до 50");

    var created = repo.Create(request.Model.Trim(), request.Brand.Trim(), request.Price, request.Size);

    // Адрес созданного ресурса без привязки к конкретному хосту
    var location = $"/api/sneakers/{created.Id}";
    ctx.Response.Headers.Location = location;

    return Results.Created(location, created);
});

app.Run();

// Нужен для проекта с испытаниями
public partial class Program { }
