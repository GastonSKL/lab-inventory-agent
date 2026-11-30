using LabInventory.Api.Data;
using LabInventory.Api.Domain;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace LabInventory.Api.Endpoints;

public static class RestockOrderEndpoints
{
    public static RouteGroupBuilder MapRestockOrderEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/orders").WithTags("Restock orders");

        group.MapGet("/", ListOrders)
            .WithSummary("Pedidos de reposición, opcionalmente filtrados por estado (Pending, Received, Cancelled).");

        group.MapGet("/{id:int}", GetOrder)
            .WithSummary("Detalle de un pedido de reposición.");

        group.MapPost("/", CreateOrder)
            .WithSummary("Crea orden de reposición. Devuelve 409 si ya hay una orden pendiente para el producto.");

        return group;
    }

    private static async Task<Results<
        Created<RestockOrderView>,
        NotFound<ProblemDetails>,
        Conflict<ProblemDetails>>> CreateOrder(
        CreateRestockOrderRequest request, InventoryDbContext db, CancellationToken ct, TimeProvider time)
    {
        var product = await db.Products.FirstOrDefaultAsync(p => p.Id == request.ProductId, ct);
        if (product is null)
        {
            return TypedResults.NotFound(new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "Not Found",
                Detail = $"Product with id {request.ProductId} not found."
            });
        }

        var hasPending = await db.RestockOrders.AnyAsync(
            o => o.ProductId == request.ProductId && o.Status == RestockOrderStatus.Pending, ct);

        if (hasPending)
        {
            return TypedResults.Conflict(PendingConflict(request.ProductId));
        }

        var order = new RestockOrder
        {
            ProductId = request.ProductId,
            RequestedBy = request.RequestedBy,
            Quantity = request.Quantity,
            Status = RestockOrderStatus.Pending,
            CreatedAtUtc = time.GetUtcNow().UtcDateTime,
            Notes = request.Notes,
            Product = product
        };

        db.RestockOrders.Add(order);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqliteException { SqliteExtendedErrorCode: 2067 })
        {
            return TypedResults.Conflict(PendingConflict(request.ProductId));
        }

        return TypedResults.Created($"/api/orders/{order.Id}", RestockOrderView.From(order));
    }

    private static async Task<Ok<List<RestockOrderView>>> ListOrders(
        InventoryDbContext db, CancellationToken ct, RestockOrderStatus? status = null)
    {
        var query = db.RestockOrders.AsNoTracking().Include(o => o.Product).AsQueryable();

        if (status is not null)
        {
            query = query.Where(o => o.Status == status);
        }

        var orders = await query.OrderByDescending(o => o.CreatedAtUtc).ToListAsync(ct);

        return TypedResults.Ok(orders.Select(RestockOrderView.From).ToList());
    }

    private static async Task<Results<Ok<RestockOrderView>, NotFound>> GetOrder(
        int id, InventoryDbContext db, CancellationToken ct)
    {
        var order = await db.RestockOrders.AsNoTracking()
            .Include(o => o.Product)
            .FirstOrDefaultAsync(o => o.Id == id, ct);

        return order is null ? TypedResults.NotFound() : TypedResults.Ok(RestockOrderView.From(order));
    }

    private static ProblemDetails PendingConflict(int productId) => new()
    {
        Status = StatusCodes.Status409Conflict,
        Title = "Duplicate restock order",
        Detail = $"There is already a pending restock order for product {productId}."
    };

    
}