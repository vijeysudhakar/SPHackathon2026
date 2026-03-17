using FleetDocs.Api.Data;
using FleetDocs.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace FleetDocs.Api.Repositories;

public interface ITruckRepository : IRepository<Truck>
{
    Task<IEnumerable<Truck>> GetByCustomerIdAsync(Guid customerId);
    Task<Truck?> GetByIdWithDocumentsAsync(Guid id);
}

public class TruckRepository : ITruckRepository
{
    private readonly FleetDocsDbContext _db;

    public TruckRepository(FleetDocsDbContext db)
    {
        _db = db;
    }

    public async Task<Truck?> GetByIdAsync(Guid id) =>
        await _db.Trucks.FindAsync(id);

    public async Task<IEnumerable<Truck>> GetAllAsync() =>
        await _db.Trucks
            .Include(t => t.Documents)
            .Include(t => t.Customer)
            .OrderBy(t => t.RegistrationNumber)
            .ToListAsync();

    public async Task<Truck> AddAsync(Truck entity)
    {
        _db.Trucks.Add(entity);
        await _db.SaveChangesAsync();
        return entity;
    }

    public async Task UpdateAsync(Truck entity)
    {
        _db.Trucks.Update(entity);
        await _db.SaveChangesAsync();
    }

    public async Task DeleteAsync(Guid id)
    {
        var entity = await _db.Trucks.FindAsync(id);
        if (entity is not null)
        {
            _db.Trucks.Remove(entity);
            await _db.SaveChangesAsync();
        }
    }

    public async Task<IEnumerable<Truck>> GetByCustomerIdAsync(Guid customerId) =>
        await _db.Trucks
            .Include(t => t.Documents)
            .Where(t => t.CustomerId == customerId)
            .OrderBy(t => t.RegistrationNumber)
            .ToListAsync();

    public async Task<Truck?> GetByIdWithDocumentsAsync(Guid id) =>
        await _db.Trucks
            .Include(t => t.Documents)
            .FirstOrDefaultAsync(t => t.Id == id);
}
