namespace FleetDocs.Api.Models;

public class Truck
{
    public Guid Id { get; set; }
    public Guid CustomerId { get; set; }
    public string RegistrationNumber { get; set; } = string.Empty;
    public string Make { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public int Year { get; set; }
    public string VinNumber { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public Customer Customer { get; set; } = null!;
    public ICollection<ComplianceDocument> Documents { get; set; } = new List<ComplianceDocument>();
}
