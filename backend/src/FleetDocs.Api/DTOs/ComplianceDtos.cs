using FleetDocs.Api.Models;

namespace FleetDocs.Api.DTOs;

public record ExpiringDocumentResponse(
    Guid DocumentId,
    Guid TruckId,
    string TruckRegistration,
    string CustomerName,
    DocumentType DocumentType,
    DateTime ExpiryDate,
    int DaysUntilExpiry
);
