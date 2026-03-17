using FleetDocs.Api.DTOs;
using FleetDocs.Api.Services;

namespace FleetDocs.Api.Endpoints;

public static class TruckEndpoints
{
    public static void MapTruckEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/trucks").WithTags("Trucks");

        group.MapPost("/", async (CreateTruckRequest request, ITruckService service) =>
        {
            var result = await service.CreateAsync(request);
            return Results.Created($"/api/trucks/{result.Id}", result);
        })
        .WithName("CreateTruck")
        .WithDescription("Register a new truck under a customer")
        .Produces<TruckResponse>(StatusCodes.Status201Created)
        .WithOpenApi();

        group.MapGet("/{customerId:guid}", async (Guid customerId, ITruckService service) =>
        {
            var results = await service.GetByCustomerIdAsync(customerId);
            return Results.Ok(results);
        })
        .WithName("GetTrucksByCustomer")
        .WithDescription("Retrieve all trucks belonging to a specific customer")
        .Produces<IEnumerable<TruckResponse>>()
        .WithOpenApi();
    }
}
