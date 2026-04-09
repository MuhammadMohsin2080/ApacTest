using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ApacTest.Application.DTOs;
using ApacTest.Infrastructure.Persistence;
using FluentAssertions;

namespace ApacTest.Api.Tests;

[TestFixture]
public class OrdersApiTests
{
    private TestWebApplicationFactory _factory = null!;
    private HttpClient _client = null!;

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNameCaseInsensitive = true
    };

    [SetUp]
    public void SetUp()
    {
        _factory = new TestWebApplicationFactory();
        _client = _factory.CreateClient();
    }

    [TearDown]
    public void TearDown()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    [Test]
    public async Task CreateOrder_HappyPath_ShouldReturn201()
    {
        var request = new CreateOrderRequest(
            DataSeeder.ParentId,
            DataSeeder.StudentId,
            DataSeeder.CanteenId,
            new DateOnly(2026, 4, 6),
            new List<OrderItemDto>
            {
                new(DataSeeder.MenuItem1Id, 2),
                new(DataSeeder.MenuItem2Id, 1)
            });

        var response = await _client.PostAsJsonAsync("/orders", request);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var order = await response.Content.ReadFromJsonAsync<OrderResponse>(JsonOpts);
        order.Should().NotBeNull();
        order!.TotalAmount.Should().Be(14.00m);
        order.Items.Should().HaveCount(2);
    }

    [Test]
    public async Task CreateOrder_PastCutOff_ShouldReturn422()
    {
        _factory.FakeUtcNow = new DateTime(2026, 4, 6, 10, 0, 0);

        var request = new CreateOrderRequest(
            DataSeeder.ParentId,
            DataSeeder.StudentId,
            DataSeeder.CanteenId,
            new DateOnly(2026, 4, 6),
            new List<OrderItemDto> { new(DataSeeder.MenuItem1Id, 1) });

        var response = await _client.PostAsJsonAsync("/orders", request);

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
    }

    [Test]
    public async Task CreateOrder_InsufficientBalance_ShouldReturn422()
    {
        var request = new CreateOrderRequest(
            DataSeeder.ParentId,
            DataSeeder.StudentId,
            DataSeeder.CanteenId,
            new DateOnly(2026, 4, 6),
            new List<OrderItemDto> { new(DataSeeder.MenuItem1Id, 50) });

        var response = await _client.PostAsJsonAsync("/orders", request);

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        var body = await response.Content.ReadAsStringAsync();
        body.Should().Contain("wallet");
    }

    [Test]
    public async Task CreateOrder_AllergenConflict_ShouldReturn422()
    {
        var request = new CreateOrderRequest(
            DataSeeder.ParentId,
            DataSeeder.StudentId,
            DataSeeder.CanteenId,
            new DateOnly(2026, 4, 6),
            new List<OrderItemDto> { new(DataSeeder.MenuItem3Id, 1) });

        var response = await _client.PostAsJsonAsync("/orders", request);

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        var body = await response.Content.ReadAsStringAsync();
        body.Should().Contain("allergen");
    }

    [Test]
    public async Task CreateOrder_InsufficientStock_ShouldReturn422()
    {
        var request = new CreateOrderRequest(
            DataSeeder.ParentId,
            DataSeeder.StudentId,
            DataSeeder.CanteenId,
            new DateOnly(2026, 4, 6),
            new List<OrderItemDto> { new(DataSeeder.MenuItem2Id, 31) });

        var response = await _client.PostAsJsonAsync("/orders", request);

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        var body = await response.Content.ReadAsStringAsync();
        body.Should().Contain("stock");
    }

    [Test]
    public async Task CreateOrder_WithIdempotencyKey_ShouldReturnSameOrder()
    {
        var request = new CreateOrderRequest(
            DataSeeder.ParentId,
            DataSeeder.StudentId,
            DataSeeder.CanteenId,
            new DateOnly(2026, 4, 6),
            new List<OrderItemDto> { new(DataSeeder.MenuItem1Id, 1) });

        _client.DefaultRequestHeaders.Add("Idempotency-Key", "idem-123");
        var response1 = await _client.PostAsJsonAsync("/orders", request);
        var order1 = await response1.Content.ReadFromJsonAsync<OrderResponse>(JsonOpts);

        var response2 = await _client.PostAsJsonAsync("/orders", request);
        var order2 = await response2.Content.ReadFromJsonAsync<OrderResponse>(JsonOpts);

        order1!.Id.Should().Be(order2!.Id);
        order1.TotalAmount.Should().Be(order2.TotalAmount);
    }

    [Test]
    public async Task GetOrder_ExistingOrder_ShouldReturn200()
    {
        var request = new CreateOrderRequest(
            DataSeeder.ParentId,
            DataSeeder.StudentId,
            DataSeeder.CanteenId,
            new DateOnly(2026, 4, 6),
            new List<OrderItemDto> { new(DataSeeder.MenuItem1Id, 1) });

        var createResponse = await _client.PostAsJsonAsync("/orders", request);
        var created = await createResponse.Content.ReadFromJsonAsync<OrderResponse>(JsonOpts);

        var response = await _client.GetAsync($"/orders/{created!.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var order = await response.Content.ReadFromJsonAsync<OrderResponse>(JsonOpts);
        order!.Id.Should().Be(created.Id);
    }

    [Test]
    public async Task GetOrder_NonExistentOrder_ShouldReturn404()
    {
        var response = await _client.GetAsync($"/orders/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Test]
    public async Task CreateOrder_EmptyItems_ShouldReturn400()
    {
        var request = new CreateOrderRequest(
            DataSeeder.ParentId,
            DataSeeder.StudentId,
            DataSeeder.CanteenId,
            new DateOnly(2026, 4, 6),
            new List<OrderItemDto>());

        var response = await _client.PostAsJsonAsync("/orders", request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}
