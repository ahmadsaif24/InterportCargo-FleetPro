using InterportCargo.BusinessLogic.Entities;
using InterportCargo.DataAccess.Data;
using InterportCargo.DataAccess.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace InterportCargo.DataAccess.Repositories;

public class EFQuotationRequestRepository : IQuotationRequestRepository
{
    private readonly InterportCargoDbContext _context;

    public EFQuotationRequestRepository(InterportCargoDbContext context)
    {
        _context = context;
    }

    public async Task<(IReadOnlyList<QuotationRequest> Items, int TotalCount)> GetPagedByCustomerAsync(
        int customerId,
        QuotationRequestStatus? status,
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        var query = _context.QuotationRequests
            .Where(q => q.CustomerId == customerId);

        if (status.HasValue)
        {
            query = query.Where(q => q.Status == status.Value);
        }

        var totalCount = await query.CountAsync(ct);

        var items = await query
            .OrderByDescending(q => q.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return (items, totalCount);
    }

    public async Task<QuotationRequest?> GetByIdForCustomerAsync(
        int id,
        int customerId,
        CancellationToken ct = default)
    {
        return await _context.QuotationRequests
            .Include(q => q.Customer)
            .FirstOrDefaultAsync(q => q.Id == id && q.CustomerId == customerId, ct);
    }

    public async Task<(IReadOnlyList<QuotationRequest> Items, int TotalCount)> GetPagedForStaffAsync(
        QuotationRequestStatus? status,
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        var query = _context.QuotationRequests
            .Include(q => q.Customer)
            .AsQueryable();

        if (status.HasValue)
        {
            query = query.Where(q => q.Status == status.Value);
        }

        var totalCount = await query.CountAsync(ct);

        var items = await query
            .OrderByDescending(q => q.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return (items, totalCount);
    }

    public async Task<QuotationRequest?> GetByIdForStaffAsync(
        int id,
        CancellationToken ct = default)
    {
        return await _context.QuotationRequests
            .Include(q => q.Customer)
            .FirstOrDefaultAsync(q => q.Id == id, ct);
    }

    public async Task<IReadOnlyList<QuotationRequest>> GetRejectedMessagesByCustomerAsync(
        int customerId,
        int count,
        CancellationToken ct = default)
    {
        return await _context.QuotationRequests
            .Where(q => q.CustomerId == customerId
                && q.Status == QuotationRequestStatus.Rejected
                && q.RejectionMessage != null
                && q.RejectionMessage != string.Empty)
            .OrderByDescending(q => q.ReviewedAt ?? q.CreatedAt)
            .Take(count)
            .ToListAsync(ct);
    }

    public async Task AddAsync(
        QuotationRequest request,
        CancellationToken ct = default)
    {
        _context.QuotationRequests.Add(request);
        await _context.SaveChangesAsync(ct);
    }
    public async Task UpdateAsync(
        QuotationRequest request, 
        CancellationToken ct = default)
    {
        _context.QuotationRequests.Update(request);
        await _context.SaveChangesAsync(ct);
    }
}
