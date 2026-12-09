using LabInventory.Api.Domain;
using System.ComponentModel.DataAnnotations;

namespace LabInventory.Api.Endpoints;

public record CreateRestockOrderRequest(
    [Range(1, int.MaxValue)]  int ProductId,
    [Range(typeof(decimal), "0.01", "10000", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)] decimal Quantity,
    [Required, StringLength(100)] string RequestedBy,
    [StringLength(500)] string? Notes);

public record CreateStockAdjustmentRequest(
    [Range(typeof(decimal), "-10000", "10000", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)] decimal Delta,
    [Required, MinLength(5), MaxLength(500)] string Reason,
    [Required, MaxLength(100)] string AdjustedBy);

public record StockAdjustmentView(
    int Id,
    int LotId,
    string LotNumber,
    decimal Delta,
    string Unit,
    string Reason,
    string AdjustedBy,
    decimal NewQuantity,
    DateTime CreatedAtUtc);

public record ProductSummary(int Id, string Sku, string Name, string Category, string Unit);

public record ProductDetail(
    int Id,
    string Sku,
    string Name,
    string Category,
    string Unit,
    decimal ReorderPoint,
    string? StorageConditions);

public record LotStock(int Id, string LotNumber, decimal Quantity, DateOnly? ExpirationDate, bool IsExpired);

public record ProductStock(
    int ProductId,
    string Sku,
    string Name,
    string Unit,
    decimal ReorderPoint,
    decimal AvailableQuantity,
    decimal ExpiredQuantity,
    bool BelowReorderPoint,
    IReadOnlyList<LotStock> Lots);

public record ExpiringLot(
    int LotId,
    string LotNumber,
    int ProductId,
    string Sku,
    string ProductName,
    decimal Quantity,
    string Unit,
    DateOnly ExpirationDate,
    int DaysUntilExpiration);

public record RestockOrderView(
    int Id,
    int ProductId,
    string Sku,
    string ProductName,
    decimal Quantity,
    string Unit,
    string Status,
    DateTime CreatedAtUtc,
    string RequestedBy,
    string? Notes)
{
    public static RestockOrderView From(RestockOrder o) => new(
        o.Id, o.ProductId, o.Product.Sku, o.Product.Name, o.Quantity, o.Product.Unit,
        o.Status.ToString(), o.CreatedAtUtc, o.RequestedBy, o.Notes);
}
