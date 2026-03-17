namespace FleetDocs.Api.DTOs;

public record CreateTruckRequest(
    Guid CustomerId,
    string RegistrationNumber,
    string Make,
    string Model,
    int Year,
    string VinNumber
);

public record TruckResponse(
    Guid Id,
    Guid CustomerId,
    string RegistrationNumber,
    string Make,
    string Model,
    int Year,
    string VinNumber,
    bool IsActive,
    DateTime CreatedAt,
    int DocumentCount
);
