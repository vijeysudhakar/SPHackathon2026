using FleetDocs.Api.Data;
using FleetDocs.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace FleetDocs.Api.Repositories;

public interface ICustomerRepository : IRepository<Customer>
{
    Task<Customer?> GetByIdWithTrucksAsync(Guid id);
}

public class CustomerRepository : ICustomerRepository
{
    private readonly FleetDocsDbContext _db;

    public CustomerRepository(FleetDocsDbContext db)
    {
        _db = db;
    }

    public async Task<Customer?> GetByIdAsync(Guid id) =>
        await _db.Customers.FindAsync(id);

    public async Task<IEnumerable<Customer>> GetAllAsync() =>
        await _db.Customers
            .Include(c => c.Trucks)
            .OrderBy(c => c.Name)
            .ToListAsync();

    public async Task<Customer> AddAsync(Customer entity)
    {
        _db.Customers.Add(entity);
        await _db.SaveChangesAsync();
        return entity;
    }

    public async Task UpdateAsync(Customer entity)
    {
        _db.Customers.Update(entity);
        await _db.SaveChangesAsync();
    }

    public async Task DeleteAsync(Guid id)
    {
        var entity = await _db.Customers.FindAsync(id);
        if (entity is not null)
        {
            _db.Customers.Remove(entity);
            await _db.SaveChangesAsync();
        }
    }

    public async Task<Customer?> GetByIdWithTrucksAsync(Guid id) =>
        await _db.Customers
            .Include(c => c.Trucks)
                .ThenInclude(t => t.Documents)
            .FirstOrDefaultAsync(c => c.Id == id);
}
