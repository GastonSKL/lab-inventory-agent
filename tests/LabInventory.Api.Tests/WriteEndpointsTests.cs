using LabInventory.Api.Endpoints;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace LabInventory.Api.Tests
{
    public class WriteEndpointsTests(InventoryApiFactory factory) : IClassFixture<InventoryApiFactory>
    {

        private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
        {
            Converters = { new JsonStringEnumConverter() },
        };

        private readonly HttpClient _client = factory.CreateClient();

        private static CancellationToken Ct => TestContext.Current.CancellationToken;

        private async Task<T> GetJson<T>(string url)
        {
            var response = await _client.GetAsync(url, Ct);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            return (await response.Content.ReadFromJsonAsync<T>(Json, Ct))!;
        }
        private async Task<int> ProductIdBySku(string sku)
        {
            var products = await GetJson<List<ProductSummary>>($"/api/products?search={sku}");
            return Assert.Single(products).Id;
        }

        [Fact]
        public async Task Create_order_returns_201_with_location_and_pending_status()
        {
            var productId = await ProductIdBySku("REA-003");



            var response = await _client.PostAsJsonAsync("/api/orders",
                new { productId, quantity = 5, requestedBy = "test", notes = "nota" }, Ct);


            Assert.Equal(HttpStatusCode.Created, response.StatusCode);

            var order = await response.Content.ReadFromJsonAsync<RestockOrderView>(Json, Ct);

            Assert.NotNull(order);
            Assert.Equal(productId, order.ProductId);
            Assert.Equal(5, order.Quantity);
            Assert.Equal("Pending", order.Status);
            Assert.Equal("nota", order.Notes);
            Assert.Equal($"/api/orders/{order.Id}", response.Headers.Location?.ToString());
            Assert.Equal(InventoryApiFactory.FixedNow.UtcDateTime, order.CreatedAtUtc);

        }

        [Fact]
        public async Task Create_order_returns_conflict_409_when_product_is_already_ordered()
        {
            var productId = await ProductIdBySku("REA-004");

            var response = await _client.PostAsJsonAsync("/api/orders",
                new { productId, quantity = 5, requestedBy = "test", notes = "nota" }, Ct);
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            var response2 = await _client.PostAsJsonAsync("/api/orders",
                new { productId, quantity = 10, requestedBy = "test2", notes = "nota2" }, Ct);
            Assert.Equal(HttpStatusCode.Conflict, response2.StatusCode);

        }

        [Fact]
        public async Task Create_order_returns_409_when_its_already_ordered_and_another_request_is_sent()
        {
            var productId = await ProductIdBySku("REA-002");

            var response = await _client.PostAsJsonAsync("/api/orders",
                new { productId, quantity = 5, requestedBy = "test", notes = "nota" }, Ct);

            Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);

            var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(Json, Ct);

            Assert.NotNull(problem);
            Assert.Equal(409, problem.Status);
            Assert.False(string.IsNullOrWhiteSpace(problem.Detail));

            var pendingOrders = await GetJson<List<RestockOrderView>>("/api/orders?status=Pending");

            Assert.Single(pendingOrders, o => o.ProductId == productId);
        }

        [Fact]
        public async Task Create_order_returns_404_when_product_does_not_exist()
        {
            var fakeProductId = 9999;

            var response = await _client.PostAsJsonAsync("/api/orders",
                new { productId = fakeProductId, quantity = 5, requestedBy = "test", notes = "nota" }, Ct);

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
            var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(Json, Ct);
            Assert.NotNull(problem);
            Assert.Contains("9999", problem.Detail);
            var pendingOrders = await GetJson<List<RestockOrderView>>("/api/orders?status=Pending");
            Assert.DoesNotContain(pendingOrders, o => o.ProductId == fakeProductId);
        }

        [Fact]
        public async Task Create_order_returns_201_when_product_quantity_is_decimal()
        {
            var productId = await ProductIdBySku("REA-006");

            var response = await _client.PostAsJsonAsync("/api/orders",
                new { productId, quantity = 0.5m, requestedBy = "test", notes = "nota" }, Ct);

            Assert.Equal(HttpStatusCode.Created, response.StatusCode);

            var order = await response.Content.ReadFromJsonAsync<RestockOrderView>(Json, Ct);

            Assert.NotNull(order);
            Assert.Equal(productId, order.ProductId);
            Assert.Equal(0.5m, order.Quantity);

            var pendingOrders = await GetJson<List<RestockOrderView>>("/api/orders?status=Pending");
            Assert.Single(pendingOrders, o => o.ProductId == productId);
            Assert.Equal(0.5m, pendingOrders.Single(o => o.ProductId == productId).Quantity);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(0.005)]
        [InlineData(10001)]
        public async Task Create_order_returns_400_when_quantity_is_out_of_range(double quantity)
        {

            var productId = await ProductIdBySku("REA-005");

            var response = await _client.PostAsJsonAsync("/api/orders",
                new { productId, quantity, requestedBy = "test", notes = "nota" }, Ct);

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

            var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(Json, Ct);

            Assert.NotNull(problem);
            Assert.Contains("Quantity", problem.Errors.Keys);

        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData(" ")]
        public async Task Create_order_returns_400_when_requested_by_is_missing(string? requestedBy)
        {
            var productId = await ProductIdBySku("REA-005");

            var response = await _client.PostAsJsonAsync("/api/orders",
                new { productId, quantity = 5, requestedBy, notes = "nota" }, Ct);

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

            var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(Json, Ct);

            Assert.NotNull(problem);
            Assert.Contains("RequestedBy", problem.Errors.Keys);
        }

        [Fact]
        public async Task Create_order_returns_400_when_notes_exceed_500_characters()
        {
            var productId = await ProductIdBySku("REA-005");

            var testNotes = new string('a', 501);

            var response = await _client.PostAsJsonAsync("/api/orders",
                new { productId, quantity = 5, requestedBy = "test", notes = testNotes }, Ct);

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

            var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(Json, Ct);

            Assert.NotNull(problem);
            Assert.Contains("Notes", problem.Errors.Keys);
        }
    }
}
