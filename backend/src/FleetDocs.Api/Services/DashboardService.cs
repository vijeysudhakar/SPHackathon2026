using FleetDocs.Api.DTOs;
using FleetDocs.Api.Models;
using FleetDocs.Api.Repositories;

namespace FleetDocs.Api.Services;

public interface IDashboardService
{
    Task<DashboardResponse> GetDashboardAsync();
}

public class DashboardService : IDashboardService
{
    private static readonly DocumentType[] MandatoryDocTypes =
    {
        DocumentType.VehicleRegistration,
        DocumentType.Insurance,
        DocumentType.PermitFitnessCertificate,
        DocumentType.PollutionCertificate,
        DocumentType.MaintenanceReport
    };

    private readonly ICustomerRepository _customerRepo;
    private readonly ITruckRepository _truckRepo;
    private readonly IDocumentRepository _documentRepo;

    public DashboardService(
        ICustomerRepository customerRepo,
        ITruckRepository truckRepo,
        IDocumentRepository documentRepo)
    {
        _customerRepo = customerRepo;
        _truckRepo = truckRepo;
        _documentRepo = documentRepo;
    }

    public async Task<DashboardResponse> GetDashboardAsync()
    {
        var customers = (await _customerRepo.GetAllAsync()).ToList();
        var trucks = (await _truckRepo.GetAllAsync()).ToList();
        var allDocs = (await _documentRepo.GetAllWithRelationsAsync()).ToList();

        var totalCustomers = customers.Count;
        var totalTrucks = trucks.Count;
        var totalDocuments = allDocs.Count;

        var expiringCutoff = DateTime.UtcNow.AddDays(30);
        var expiringCount = allDocs.Count(d =>
            d.ExpiryDate <= expiringCutoff && d.ExpiryDate >= DateTime.UtcNow);

        var truckComplianceItems = new List<TruckComplianceDto>();
        var totalMissing = 0;

        foreach (var truck in trucks)
        {
            var truckDocs = allDocs
                .Where(d => d.TruckId == truck.Id)
                .ToList();

            var uploadedTypes = truckDocs
                .Select(d => d.DocumentType)
                .Distinct()
                .ToHashSet();

            var missingDocs = MandatoryDocTypes
                .Where(dt => !uploadedTypes.Contains(dt))
                .Select(dt => dt.ToString())
                .ToList();

            var uploadedCount = MandatoryDocTypes.Count(dt => uploadedTypes.Contains(dt));
            var compliancePercentage = MandatoryDocTypes.Length > 0
                ? Math.Round((double)uploadedCount / MandatoryDocTypes.Length * 100, 1)
                : 100.0;

            totalMissing += missingDocs.Count;

            var customerName = truck.Customer?.Name ?? customers
                .FirstOrDefault(c => c.Id == truck.CustomerId)?.Name ?? "Unknown";

            truckComplianceItems.Add(new TruckComplianceDto(
                truck.Id,
                truck.RegistrationNumber,
                customerName,
                MandatoryDocTypes.Length,
                uploadedCount,
                compliancePercentage,
                missingDocs
            ));
        }

        var overallCompliance = truckComplianceItems.Count > 0
            ? Math.Round(truckComplianceItems.Average(t => t.CompliancePercentage), 1)
            : 100.0;

        return new DashboardResponse(
            totalCustomers,
            totalTrucks,
            totalDocuments,
            overallCompliance,
            truckComplianceItems,
            expiringCount,
            totalMissing
        );
    }
}
