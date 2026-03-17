using FleetDocs.Api.DTOs;
using FleetDocs.Api.Repositories;

namespace FleetDocs.Api.Services;

public interface IComplianceService
{
    Task<IEnumerable<ExpiringDocumentResponse>> GetExpiringDocumentsAsync(int days);
}

public class ComplianceService : IComplianceService
{
    private readonly IDocumentRepository _documentRepo;

    public ComplianceService(IDocumentRepository documentRepo)
    {
        _documentRepo = documentRepo;
    }

    public async Task<IEnumerable<ExpiringDocumentResponse>> GetExpiringDocumentsAsync(int days)
    {
        var docs = await _documentRepo.GetExpiringDocumentsAsync(days);

        return docs.Select(d => new ExpiringDocumentResponse(
            d.Id,
            d.TruckId,
            d.Truck.RegistrationNumber,
            d.Truck.Customer.Name,
            d.DocumentType,
            d.ExpiryDate,
            (int)(d.ExpiryDate - DateTime.UtcNow).TotalDays
        ));
    }
}
