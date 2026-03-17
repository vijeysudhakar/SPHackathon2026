using FleetDocs.Api.DTOs;
using FleetDocs.Api.Models;
using FleetDocs.Api.Repositories;

namespace FleetDocs.Api.Services;

public interface IDocumentService
{
    Task<DocumentResponse> UploadAsync(DocumentUploadRequest request, IFormFile file);
    Task<IEnumerable<DocumentResponse>> GetByTruckIdAsync(Guid truckId);
}

public class DocumentService : IDocumentService
{
    private readonly IDocumentRepository _documentRepo;
    private readonly ICustomerRepository _customerRepo;
    private readonly IGraphService _graphService;

    public DocumentService(
        IDocumentRepository documentRepo,
        ICustomerRepository customerRepo,
        IGraphService graphService)
    {
        _documentRepo = documentRepo;
        _customerRepo = customerRepo;
        _graphService = graphService;
    }

    public async Task<DocumentResponse> UploadAsync(DocumentUploadRequest request, IFormFile file)
    {
        var customer = await _customerRepo.GetByIdAsync(request.CustomerId)
            ?? throw new KeyNotFoundException($"Customer {request.CustomerId} not found");

        string sharePointItemId;
        await using (var stream = file.OpenReadStream())
        {
            sharePointItemId = await _graphService.UploadDocumentAsync(
                customer.ContainerId, file.FileName, stream);
        }

        var document = new ComplianceDocument
        {
            Id = Guid.NewGuid(),
            TruckId = request.TruckId,
            CustomerId = request.CustomerId,
            DocumentType = request.DocumentType,
            FileName = file.FileName,
            SharePointItemId = sharePointItemId,
            ExpiryDate = request.ExpiryDate,
            UploadedBy = request.UploadedBy,
            ApprovalStatus = ApprovalStatus.Approved,
            Version = 1,
            UploadedAt = DateTime.UtcNow
        };

        await _documentRepo.AddAsync(document);

        return new DocumentResponse(
            document.Id,
            document.TruckId,
            document.CustomerId,
            document.DocumentType,
            document.FileName,
            document.ExpiryDate,
            document.UploadedBy,
            document.ApprovalStatus,
            document.Version,
            document.UploadedAt
        );
    }

    public async Task<IEnumerable<DocumentResponse>> GetByTruckIdAsync(Guid truckId)
    {
        var docs = await _documentRepo.GetByTruckIdAsync(truckId);
        return docs.Select(d => new DocumentResponse(
            d.Id,
            d.TruckId,
            d.CustomerId,
            d.DocumentType,
            d.FileName,
            d.ExpiryDate,
            d.UploadedBy,
            d.ApprovalStatus,
            d.Version,
            d.UploadedAt
        ));
    }
}
