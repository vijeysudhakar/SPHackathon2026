namespace FleetDocs.Api.DTOs;

public record AiRiskAnalysisResponse(
    DateTime GeneratedAt,
    string OverallRiskLevel,
    int RiskScore,
    List<InsightItem> Insights,
    List<TruckRiskDto> TopRiskyTrucks,
    Dictionary<string, int> MissingDocumentSummary,
    List<TrendIndicator> ExpiryTrendIndicators
);

public record InsightItem(
    string Category,
    string Severity,
    string Message,
    string Recommendation
);

public record TruckRiskDto(
    Guid TruckId,
    string RegistrationNumber,
    string CustomerName,
    int RiskScore,
    int MissingCount,
    int ExpiringCount
);

public record TrendIndicator(
    string Period,
    int ExpiringCount,
    string Trend
);
