using FleetDocs.Api.DTOs;
using FleetDocs.Api.Services;

namespace FleetDocs.Api.Endpoints;

public static class AiEndpoints
{
    public static void MapAiEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/ai").WithTags("AI Insights");

        group.MapGet("/risk-analysis", async (IAiInsightsService service) =>
        {
            var result = await service.GetRiskAnalysisAsync();
            return Results.Ok(result);
        })
        .WithName("GetAiRiskAnalysis")
        .WithDescription("Generate AI-driven fleet risk analysis with risk scores, insights, and trend indicators")
        .Produces<AiRiskAnalysisResponse>()
        .WithOpenApi();
    }
}
