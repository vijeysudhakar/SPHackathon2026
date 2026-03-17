using FleetDocs.Api.DTOs;
using FleetDocs.Api.Services;

namespace FleetDocs.Api.Endpoints;

public static class ComplianceEndpoints
{
    public static void MapComplianceEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/compliance").WithTags("Compliance");

        group.MapGet("/expiring", async (int? days, IComplianceService service) =>
        {
            var result = await service.GetExpiringDocumentsAsync(days ?? 30);
            return Results.Ok(result);
        })
        .WithName("GetExpiringDocuments")
        .WithDescription("Retrieve documents expiring within the specified number of days (default 30)")
        .Produces<IEnumerable<ExpiringDocumentResponse>>()
        .WithOpenApi();
    }
}
