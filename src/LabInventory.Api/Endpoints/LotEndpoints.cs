using LabInventory.Api.Data;
using LabInventory.Api.Domain;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace LabInventory.Api.Endpoints;

public static class LotEndpoints
{
    public static RouteGroupBuilder MapLotEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/lots").WithTags("Lots");

        group.MapGet("/expiring", GetExpiringLots)
            .WithSummary("Lotes con stock que vencen entre hoy y los próximos N días (1 a 365, por defecto 30).");

        group.MapPost("/{lotId:int}/adjustments", CreateAdjustment)
            .WithSummary("Ajusta el stock de un lote: delta positivo suma, negativo resta. 404 si el lote no existe; 409 si el stock quedaría negativo o si se intenta sumar a un lote vencido.");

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

        var lot = await db.Lots
            .Include(l => l.Product)
            .FirstOrDefaultAsync(l => l.Id == lotId, ct);

        if(lot is null)
        {
            return TypedResults.NotFound(new ProblemDetails
            {
                Title = "Lot not found",
                Status = StatusCodes.Status404NotFound,
                Detail = $"Lot with ID {lotId} was not found."
            });
            
        }

        var today = DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);

        if(request.Delta > 0 && lot.IsExpired(today))
        {
            return TypedResults.Conflict(new ProblemDetails
            {
                Title = "Cannot increase stock of expired lot",
                Status = StatusCodes.Status409Conflict,
                Detail = $"Lot {lot.LotNumber} expired on {lot.ExpirationDate:yyyy-MM-dd} and cannot have its stock increased. Only negative adjustments (e.g. disposal) are allowed."
            });
        }

        var newQuantity = lot.Quantity + request.Delta;

        if(newQuantity < 0)
        {
            return TypedResults.Conflict(new ProblemDetails
            {
                Title = "Insufficient stock for adjustment",
                Status = StatusCodes.Status409Conflict,
                Detail = FormattableString.Invariant($"Lot {lot.LotNumber} has only {lot.Quantity} {lot.Product.Unit} in stock, cannot adjust by {request.Delta}.")
            });
        }

        lot.Quantity = newQuantity;

        var adjustment = new StockAdjustment
        {
            LotId = lot.Id,
            Delta = request.Delta,
            Reason = request.Reason,
            AdjustedBy = request.AdjustedBy,
            CreatedAtUtc = time.GetUtcNow().UtcDateTime
        };

        db.StockAdjustments.Add(adjustment);
        await db.SaveChangesAsync(ct);

        var view = new StockAdjustmentView(
            adjustment.Id,
            lot.Id,
            lot.LotNumber,
            adjustment.Delta,
            lot.Product.Unit,
            adjustment.Reason,
            adjustment.AdjustedBy,
            newQuantity,
            adjustment.CreatedAtUtc);

        return TypedResults.Created((string?)null, view);
    }

}




