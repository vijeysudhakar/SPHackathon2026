using FleetDocs.Api.DTOs;
using FleetDocs.Api.Services;

namespace FleetDocs.Api.Endpoints;

public static class CustomerEndpoints
{
    public static void MapCustomerEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/customers").WithTags("Customers");

        group.MapPost("/", async (CreateCustomerRequest request, ICustomerService service) =>
        {
            var result = await service.CreateAsync(request);
            return Results.Created($"/api/customers/{result.Id}", result);
        })
        .WithName("CreateCustomer")
        .WithDescription("Create a new customer and provision a SharePoint Embedded container")
        .Produces<CustomerResponse>(StatusCodes.Status201Created)
        .WithOpenApi();

        group.MapGet("/", async (ICustomerService service) =>
        {
            var results = await service.GetAllAsync();
            return Results.Ok(results);
        })
        .WithName("GetAllCustomers")
        .WithDescription("Retrieve all customers with their truck counts")
        .Produces<IEnumerable<CustomerResponse>>()
        .WithOpenApi();
    }
}
