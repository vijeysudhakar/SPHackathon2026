namespace FleetDocs.Api.DTOs;

public record DashboardResponse(
    int TotalCustomers,
    int TotalTrucks,
    int TotalDocuments,
    double OverallCompliancePercentage,
    List<TruckComplianceDto> TruckComplianceItems,
    int ExpiringDocumentCount,
    int MissingDocumentCount
);

public record TruckComplianceDto(
    Guid TruckId,
    string RegistrationNumber,
    string CustomerName,
    int TotalRequired,
    int UploadedCount,
    double CompliancePercentage,
    List<string> MissingDocuments
);
