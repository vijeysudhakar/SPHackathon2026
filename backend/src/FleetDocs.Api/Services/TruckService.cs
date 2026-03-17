using FleetDocs.Api.DTOs;
using FleetDocs.Api.Models;
using FleetDocs.Api.Repositories;

namespace FleetDocs.Api.Services;

public interface ITruckService
{
    Task<TruckResponse> CreateAsync(CreateTruckRequest request);
    Task<IEnumerable<TruckResponse>> GetByCustomerIdAsync(Guid customerId);
}

public class TruckService : ITruckService
{
    private readonly ITruckRepository _truckRepo;

    public TruckService(ITruckRepository truckRepo)
    {
        _truckRepo = truckRepo;
    }

    public async Task<TruckResponse> CreateAsync(CreateTruckRequest request)
    {
        var truck = new Truck
        {
            Id = Guid.NewGuid(),
            CustomerId = request.CustomerId,
            RegistrationNumber = request.RegistrationNumber,
            Make = request.Make,
            Model = request.Model,
            Year = request.Year,
            VinNumber = request.VinNumber,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        await _truckRepo.AddAsync(truck);

        return new TruckResponse(
            truck.Id,
            truck.CustomerId,
            truck.RegistrationNumber,
            truck.Make,
            truck.Model,
            truck.Year,
            truck.VinNumber,
            truck.IsActive,
            truck.CreatedAt,
            0
        );
    }

    public async Task<IEnumerable<TruckResponse>> GetByCustomerIdAsync(Guid customerId)
    {
        var trucks = await _truckRepo.GetByCustomerIdAsync(customerId);
        return trucks.Select(t => new TruckResponse(
            t.Id,
            t.CustomerId,
            t.RegistrationNumber,
            t.Make,
            t.Model,
            t.Year,
            t.VinNumber,
            t.IsActive,
            t.CreatedAt,
            t.Documents.Count
        ));
    }
}
