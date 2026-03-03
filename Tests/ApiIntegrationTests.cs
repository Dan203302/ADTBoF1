using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Pr1.MinWebService.Domain;

namespace Pr1.MinWebService.Tests;

/// <summary>
/// Интеграционные тесты веб-службы через WebApplicationFactory.
/// </summary>
public sealed class ApiIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public ApiIntegrationTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
    }

    // ───── GET /api/sneakers ─────

    [Fact]
    public async Task GetAll_ReturnsOkAndEmptyList()
    {
        var response = await _client.GetAsync("/api/sneakers");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var items = await response.Content.ReadFromJsonAsync<Sneaker[]>(JsonOpts);
        Assert.NotNull(items);
    }

    // ───── POST /api/sneakers — успешное создание ─────

    [Fact]
    public async Task Post_ValidSneaker_ReturnsCreated()
    {
        var request = new CreateSneakerRequest("Air Max 90", "Nike", 12000m, 42);
        var response = await _client.PostAsJsonAsync("/api/sneakers", request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var created = await response.Content.ReadFromJsonAsync<Sneaker>(JsonOpts);
        Assert.NotNull(created);
        Assert.Equal("Air Max 90", created!.Model);
        Assert.Equal("Nike", created.Brand);
        Assert.Equal(12000m, created.Price);
        Assert.Equal(42, created.Size);
        Assert.NotEqual(Guid.Empty, created.Id);

        // Заголовок Location должен содержать путь к новому ресурсу
        Assert.Contains($"/api/sneakers/{created.Id}", response.Headers.Location?.ToString() ?? "");
    }

    // ───── POST + GET по id — полный цикл ─────

    [Fact]
    public async Task CreateThenGetById_ReturnsTheSameSneaker()
    {
        var request = new CreateSneakerRequest("Superstar", "Adidas", 9500m, 43);
        var postResponse = await _client.PostAsJsonAsync("/api/sneakers", request);
        var created = await postResponse.Content.ReadFromJsonAsync<Sneaker>(JsonOpts);

        var getResponse = await _client.GetAsync($"/api/sneakers/{created!.Id}");
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);

        var fetched = await getResponse.Content.ReadFromJsonAsync<Sneaker>(JsonOpts);
        Assert.Equal(created.Id, fetched!.Id);
        Assert.Equal(created.Model, fetched.Model);
        Assert.Equal(created.Brand, fetched.Brand);
        Assert.Equal(created.Price, fetched.Price);
        Assert.Equal(created.Size, fetched.Size);
    }

    // ───── GET /api/sneakers/{id} — несуществующий id ─────

    [Fact]
    public async Task GetById_NotFound_ReturnsUnifiedError()
    {
        var response = await _client.GetAsync($"/api/sneakers/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOpts);
        Assert.NotNull(error);
        Assert.Equal("not_found", error!.Code);
        Assert.False(string.IsNullOrWhiteSpace(error.RequestId));
    }

    // ───── POST — пустая модель ─────

    [Fact]
    public async Task Post_EmptyModel_ReturnsBadRequest()
    {
        var request = new CreateSneakerRequest("", "Nike", 10000m, 42);
        var response = await _client.PostAsJsonAsync("/api/sneakers", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOpts);
        Assert.NotNull(error);
        Assert.Equal("validation", error!.Code);
        Assert.Contains("model", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    // ───── POST — слишком длинное название модели ─────

    [Fact]
    public async Task Post_TooLongModel_ReturnsBadRequest()
    {
        var longModel = new string('A', 201);
        var request = new CreateSneakerRequest(longModel, "Nike", 10000m, 42);
        var response = await _client.PostAsJsonAsync("/api/sneakers", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOpts);
        Assert.Equal("validation", error!.Code);
        Assert.Contains("model", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    // ───── POST — пустой бренд ─────

    [Fact]
    public async Task Post_EmptyBrand_ReturnsBadRequest()
    {
        var request = new CreateSneakerRequest("Air Max 90", "", 10000m, 42);
        var response = await _client.PostAsJsonAsync("/api/sneakers", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOpts);
        Assert.Equal("validation", error!.Code);
        Assert.Contains("brand", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    // ───── POST — отрицательная цена ─────

    [Fact]
    public async Task Post_NegativePrice_ReturnsBadRequest()
    {
        var request = new CreateSneakerRequest("Air Max 90", "Nike", -500m, 42);
        var response = await _client.PostAsJsonAsync("/api/sneakers", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOpts);
        Assert.Equal("validation", error!.Code);
        Assert.Contains("price", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    // ───── POST — нулевая цена ─────

    [Fact]
    public async Task Post_ZeroPrice_ReturnsBadRequest()
    {
        var request = new CreateSneakerRequest("Air Max 90", "Nike", 0m, 42);
        var response = await _client.PostAsJsonAsync("/api/sneakers", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOpts);
        Assert.Equal("validation", error!.Code);
        Assert.Contains("price", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    // ───── POST — размер вне диапазона (слишком маленький) ─────

    [Fact]
    public async Task Post_SizeTooSmall_ReturnsBadRequest()
    {
        var request = new CreateSneakerRequest("Air Max 90", "Nike", 10000m, 20);
        var response = await _client.PostAsJsonAsync("/api/sneakers", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOpts);
        Assert.Equal("validation", error!.Code);
        Assert.Contains("size", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    // ───── POST — размер вне диапазона (слишком большой) ─────

    [Fact]
    public async Task Post_SizeTooBig_ReturnsBadRequest()
    {
        var request = new CreateSneakerRequest("Air Max 90", "Nike", 10000m, 55);
        var response = await _client.PostAsJsonAsync("/api/sneakers", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOpts);
        Assert.Equal("validation", error!.Code);
        Assert.Contains("size", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    // ───── Заголовок X-Request-Id присутствует в каждом ответе ─────

    [Fact]
    public async Task EveryResponse_ContainsRequestIdHeader()
    {
        var response = await _client.GetAsync("/api/sneakers");
        Assert.True(response.Headers.Contains("X-Request-Id"));

        var requestId = response.Headers.GetValues("X-Request-Id").First();
        Assert.False(string.IsNullOrWhiteSpace(requestId));
    }

    [Fact]
    public async Task ErrorResponse_ContainsSameRequestIdAsHeader()
    {
        var response = await _client.GetAsync($"/api/sneakers/{Guid.NewGuid()}");

        var headerRequestId = response.Headers.GetValues("X-Request-Id").First();
        var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOpts);

        Assert.Equal(headerRequestId, error!.RequestId);
    }
}
