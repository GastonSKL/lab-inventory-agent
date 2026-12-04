using System.ComponentModel.DataAnnotations;
using LabInventory.Api.Data;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LabInventory.Api.Endpoints;

public static class LotEndpoints
{
    public static RouteGroupBuilder MapLotEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/lots").WithTags("Lots");

        group.MapGet("/expiring", GetExpiringLots)
            .WithSummary("Lotes con stock que vencen entre hoy y los próximos N días (1 a 365, por defecto 30).");

        group.MapPost("/{lotId:int}/adjustments", CreateAdjustment)
            .WithSummary("Crea un ajuste de stock para un lote. Devuelve 404 si el lote no existe.");

        return group;
    }

    private static async Task<Ok<List<ExpiringLot>>> GetExpiringLots(
        InventoryDbContext db,
        TimeProvider time,
        CancellationToken ct,
        [Range(1, 365)] int days = 30)
    {
        var today = DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);
        var limit = today.AddDays(days);

        var lots = await db.Lots.AsNoTracking()
            .Include(l => l.Product)
            .Where(l => l.ExpirationDate != null && l.ExpirationDate >= today && l.ExpirationDate <= limit)
            .OrderBy(l => l.ExpirationDate)
            .ToListAsync(ct);

        var result = lots
            .Where(l => l.Quantity > 0)
            .Select(l => new ExpiringLot(
                l.Id, l.LotNumber, l.ProductId, l.Product.Sku, l.Product.Name, l.Quantity, l.Product.Unit,
                l.ExpirationDate!.Value, l.ExpirationDate.Value.DayNumber - today.DayNumber))
            .ToList();

        return TypedResults.Ok(result);
    }


    private static async Task<Results<Created<StockAdjustmentView>, NotFound<ProblemDetails>, ValidationProblem, Conflict<ProblemDetails>>> CreateAdjustment(
        int lotId,
        CreateStockAdjustmentRequest request,
        InventoryDbContext db,
        CancellationToken ct,
        TimeProvider time
        )
    {

        if (request.Delta == 0)
        {
            return TypedResults.ValidationProblem(
                new Dictionary<string, string[]>
                {
                    ["Delta"] = ["Delta must be non-zero."]
                });
        }



    }

}




