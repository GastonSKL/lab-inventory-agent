using LabInventory.Api.Endpoints;
using Microsoft.AspNetCore.Mvc;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace LabInventory.Api.Tests
{
    public class StockAdjustmentTests(InventoryApiFactory factory) : IClassFixture<InventoryApiFactory>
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

        private async Task<LotStock> LotBySku(string sku, string lotNumber)
        {

            var productId = await ProductIdBySku(sku);
            var productStock = await GetJson<ProductStock>($"/api/products/{productId}/stock");
            return Assert.Single(productStock.Lots, l => l.LotNumber == lotNumber);
        }

        [Fact]
        public async Task Create_adjustment_returns_201_and_subtracts_stock()
        {
            var lot = await LotBySku("REA-005", "ME-2407");
            var newQuantity = lot.Quantity - 2;
            var response = await _client.PostAsJsonAsync($"/api/lots/{lot.Id}/adjustments",
                new { delta = -2, reason = "tests", adjustedBy = "tester" }, Ct);
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            var adjustment = await response.Content.ReadFromJsonAsync<StockAdjustmentView>(Json, Ct);
            Assert.NotNull(adjustment);
            Assert.Equal(lot.Id, adjustment.LotId);
            Assert.Equal(-2, adjustment.Delta);
            Assert.Equal("tests", adjustment.Reason);
            Assert.Equal("tester", adjustment.AdjustedBy);
            Assert.Equal(newQuantity, adjustment.NewQuantity);

            var lotAfter = await LotBySku("REA-005", "ME-2407");
            Assert.Equal(newQuantity, lotAfter.Quantity);
            Assert.Equal("L", adjustment.Unit);
            Assert.Equal(InventoryApiFactory.FixedNow.UtcDateTime, adjustment.CreatedAtUtc);
        }

        [Fact]
        public async Task Create_adjustment_returns_201_when_adding_stock()
        {
            var lot = await LotBySku("REA-008", "CS-2404");
            var newQuantity = lot.Quantity + 2;
            var response = await _client.PostAsJsonAsync($"/api/lots/{lot.Id}/adjustments",
                new { delta = 2, reason = "tests", adjustedBy = "tester" }, Ct);
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            var adjustment = await response.Content.ReadFromJsonAsync<StockAdjustmentView>(Json, Ct);
            Assert.NotNull(adjustment);
            Assert.Equal(lot.Id, adjustment.LotId);
            Assert.Equal(2, adjustment.Delta);
            Assert.Equal("tests", adjustment.Reason);
            Assert.Equal("tester", adjustment.AdjustedBy);
            Assert.Equal(newQuantity, adjustment.NewQuantity);

            var lotAfter = await LotBySku("REA-008", "CS-2404");
            Assert.Equal(newQuantity, lotAfter.Quantity);
        }

        [Fact]
        public async Task Create_adjustment_returns_201_when_substracting_to_a_lapsed_lot()
        {
            var lot = await LotBySku("REA-001", "ET-2401");
            var newQuantity = lot.Quantity - 2;
            var response = await _client.PostAsJsonAsync($"/api/lots/{lot.Id}/adjustments",
                new { delta = -2, reason = "tests", adjustedBy = "tester" }, Ct);
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            var lotAfter = await LotBySku("REA-001", "ET-2401");
            Assert.Equal(newQuantity, lotAfter.Quantity);
        }

        [Fact]
        public async Task Create_adjustment_returns_409_when_adding_to_a_lapsed_lot()
        {
            var lot = await LotBySku("REA-007", "AG-2312");
            var newQuantity = lot.Quantity + 2;
            var response = await _client.PostAsJsonAsync($"/api/lots/{lot.Id}/adjustments",
                new { delta = 2, reason = "tests", adjustedBy = "tester" }, Ct);
            var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(Json, Ct);
            Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
            Assert.NotNull(problem);
            Assert.Contains("2026-05-16", problem.Detail);
            var lotAfter = await LotBySku("REA-007", "AG-2312");
            Assert.Equal(lot.Quantity, lotAfter.Quantity);
        }

        [Fact]
        public async Task Create_adjustment_returns_409_when_substracting_negative_stock()
        {
            var lot = await LotBySku("CON-003", "PF-2403");
            var response = await _client.PostAsJsonAsync($"/api/lots/{lot.Id}/adjustments",
                new { delta = -3, reason = "tests", adjustedBy = "tester" }, Ct);
            var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(Json, Ct);
            Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
            Assert.NotNull(problem);
            Assert.Contains("has only 2", problem.Detail);
            var lotAfter = await LotBySku("CON-003", "PF-2403");
            Assert.Equal(lot.Quantity, lotAfter.Quantity);
        }

        [Fact]
        public async Task Create_adjustment_returns_404_when_lot_isnt_found()
        {
            var lotId = 9999;
            var response = await _client.PostAsJsonAsync($"/api/lots/{lotId}/adjustments",
                new { delta = -2, reason = "tests", adjustedBy = "tester" }, Ct);
            var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(Json, Ct);
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
            Assert.NotNull(problem);
            Assert.Contains("9999", problem.Detail);
        }

        [Theory]
        [InlineData(0, "tests", "tester", "Delta")]
        [InlineData(2, "", "tester", "Reason")]
        [InlineData(2, "abcd", "tester", "Reason")]   
        [InlineData(2, "tests", "", "AdjustedBy")]
        public async Task Create_adjustment_returns_400_when_request_is_invalid(double delta, string reason, string adjustedBy, string expectedField)
        {
            var lot = await LotBySku("REA-008", "CS-2404");
            var response = await _client.PostAsJsonAsync($"/api/lots/{lot.Id}/adjustments",
                new { delta, reason, adjustedBy }, Ct);
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(Json, Ct);
            Assert.NotNull(problem);
            Assert.Contains(expectedField, problem.Errors.Keys);
        }
    }
}
