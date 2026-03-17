using FleetDocs.Api.Data;
using FleetDocs.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace FleetDocs.Api.Repositories;

public interface IDocumentRepository : IRepository<ComplianceDocument>
{
    Task<IEnumerable<ComplianceDocument>> GetByTruckIdAsync(Guid truckId);
    Task<IEnumerable<ComplianceDocument>> GetExpiringDocumentsAsync(int days);
    Task<IEnumerable<ComplianceDocument>> GetAllWithRelationsAsync();
}

public class DocumentRepository : IDocumentRepository
{
    private readonly FleetDocsDbContext _db;

    public DocumentRepository(FleetDocsDbContext db)
    {
        _db = db;
    }

    public async Task<ComplianceDocument?> GetByIdAsync(Guid id) =>
        await _db.ComplianceDocuments.FindAsync(id);

    public async Task<IEnumerable<ComplianceDocument>> GetAllAsync() =>
        await _db.ComplianceDocuments
            .OrderByDescending(d => d.UploadedAt)
            .ToListAsync();

    public async Task<ComplianceDocument> AddAsync(ComplianceDocument entity)
    {
        _db.ComplianceDocuments.Add(entity);
        await _db.SaveChangesAsync();
        return entity;
    }

    public async Task UpdateAsync(ComplianceDocument entity)
    {
        _db.ComplianceDocuments.Update(entity);
        await _db.SaveChangesAsync();
    }

    public async Task DeleteAsync(Guid id)
    {
        var entity = await _db.ComplianceDocuments.FindAsync(id);
        if (entity is not null)
        {
            _db.ComplianceDocuments.Remove(entity);
            await _db.SaveChangesAsync();
        }
    }

    public async Task<IEnumerable<ComplianceDocument>> GetByTruckIdAsync(Guid truckId) =>
        await _db.ComplianceDocuments
            .Where(d => d.TruckId == truckId)
            .OrderByDescending(d => d.UploadedAt)
            .ToListAsync();

    public async Task<IEnumerable<ComplianceDocument>> GetExpiringDocumentsAsync(int days)
    {
        var cutoff = DateTime.UtcNow.AddDays(days);
        return await _db.ComplianceDocuments
            .Include(d => d.Truck)
                .ThenInclude(t => t.Customer)
            .Where(d => d.ExpiryDate <= cutoff && d.ExpiryDate >= DateTime.UtcNow)
            .OrderBy(d => d.ExpiryDate)
            .ToListAsync();
    }

    public async Task<IEnumerable<ComplianceDocument>> GetAllWithRelationsAsync() =>
        await _db.ComplianceDocuments
            .Include(d => d.Truck)
                .ThenInclude(t => t.Customer)
            .OrderByDescending(d => d.UploadedAt)
            .ToListAsync();
}
