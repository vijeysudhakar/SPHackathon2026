namespace FleetDocs.Api.DTOs;

public record CreateCustomerRequest(
    string Name,
    string ContactEmail
);

public record CustomerResponse(
    Guid Id,
    string Name,
    string ContainerId,
    string ContactEmail,
    DateTime CreatedAt,
    int TruckCount
);
