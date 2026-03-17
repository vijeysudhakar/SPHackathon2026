namespace FleetDocs.Api.Models;

public class ComplianceDocument
{
    public Guid Id { get; set; }
    public Guid TruckId { get; set; }
    public Guid CustomerId { get; set; }
    public DocumentType DocumentType { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string SharePointItemId { get; set; } = string.Empty;
    public DateTime ExpiryDate { get; set; }
    public string UploadedBy { get; set; } = string.Empty;
    public ApprovalStatus ApprovalStatus { get; set; } = ApprovalStatus.Pending;
    public int Version { get; set; } = 1;
    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;
    public Truck Truck { get; set; } = null!;
}
