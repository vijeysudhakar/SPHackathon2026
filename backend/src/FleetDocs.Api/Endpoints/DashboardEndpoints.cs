using FleetDocs.Api.DTOs;
using FleetDocs.Api.Services;

namespace FleetDocs.Api.Endpoints;

public static class DashboardEndpoints
{
    public static void MapDashboardEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/dashboard").WithTags("Dashboard");

        group.MapGet("/progress", async (IDashboardService service) =>
        {
            var result = await service.GetDashboardAsync();
            return Results.Ok(result);
        })
        .WithName("GetDashboardProgress")
        .WithDescription("Retrieve fleet compliance dashboard with overall statistics and per-truck compliance breakdown")
        .Produces<DashboardResponse>()
        .WithOpenApi();
    }
}
