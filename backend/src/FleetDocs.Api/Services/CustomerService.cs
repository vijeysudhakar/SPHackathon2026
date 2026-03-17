using FleetDocs.Api.DTOs;
using FleetDocs.Api.Models;
using FleetDocs.Api.Repositories;

namespace FleetDocs.Api.Services;

public interface ICustomerService
{
    Task<CustomerResponse> CreateAsync(CreateCustomerRequest request);
    Task<IEnumerable<CustomerResponse>> GetAllAsync();
    Task<CustomerResponse?> GetByIdAsync(Guid id);
}

public class CustomerService : ICustomerService
{
    private readonly ICustomerRepository _customerRepo;
    private readonly IGraphService _graphService;

    public CustomerService(ICustomerRepository customerRepo, IGraphService graphService)
    {
        _customerRepo = customerRepo;
        _graphService = graphService;
    }

    public async Task<CustomerResponse> CreateAsync(CreateCustomerRequest request)
    {
        var containerId = await _graphService.CreateContainerAsync(request.Name);

        var customer = new Customer
        {
            Id = Guid.NewGuid(),
            Name = request.Name,
            ContactEmail = request.ContactEmail,
            ContainerId = containerId,
            CreatedAt = DateTime.UtcNow
        };

        await _customerRepo.AddAsync(customer);

        return new CustomerResponse(
            customer.Id,
            customer.Name,
            customer.ContainerId,
            customer.ContactEmail,
            customer.CreatedAt,
            0
        );
    }

    public async Task<IEnumerable<CustomerResponse>> GetAllAsync()
    {
        var customers = await _customerRepo.GetAllAsync();
        return customers.Select(c => new CustomerResponse(
            c.Id,
            c.Name,
            c.ContainerId,
            c.ContactEmail,
            c.CreatedAt,
            c.Trucks.Count
        ));
    }

    public async Task<CustomerResponse?> GetByIdAsync(Guid id)
    {
        var customer = await _customerRepo.GetByIdWithTrucksAsync(id);
        if (customer is null) return null;

        return new CustomerResponse(
            customer.Id,
            customer.Name,
            customer.ContainerId,
            customer.ContactEmail,
            customer.CreatedAt,
            customer.Trucks.Count
        );
    }
}
