using FleetDocs.Api.Models;

namespace FleetDocs.Api.DTOs;

public record DocumentUploadRequest(
    Guid TruckId,
    Guid CustomerId,
    DocumentType DocumentType,
    DateTime ExpiryDate,
    string UploadedBy
);

public record DocumentResponse(
    Guid Id,
    Guid TruckId,
    Guid CustomerId,
    DocumentType DocumentType,
    string FileName,
    DateTime ExpiryDate,
    string UploadedBy,
    ApprovalStatus ApprovalStatus,
    int Version,
    DateTime UploadedAt
);

public record ExtractedMetadataResponse(
    int? DocumentType,
    string? ExpiryDate,
    string? IssueDate,
    string? DocumentNumber,
    string? VehicleNumber,
    string? HolderName,
    string? Insurer,
    Dictionary<string, string> Properties
);
