using InterportCargo.BusinessLogic.Entities;
using InterportCargo.DataAccess.Data;
using InterportCargo.DataAccess.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace InterportCargo.DataAccess.Repositories;

public class EFQuotationRepository : IQuotationRepository
{
    private readonly InterportCargoDbContext _context;

    public EFQuotationRepository(InterportCargoDbContext context)
    {
        _context = context;
    }

    public async Task<(IReadOnlyList<Quotation> Items, int TotalCount)> GetPagedAsync(
        QuotationStatus? statusFilter,
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        if (page < 1) page = 1;
        if (pageSize < 1) pageSize = 10;

        var query = _context.Quotations.Include(q => q.Customer).AsQueryable();

        if (statusFilter.HasValue)
        {
            query = query.Where(q => q.Status == statusFilter.Value);
        }

        var totalCount = await query.CountAsync(ct);

        var items = await query
            .OrderByDescending(q => q.DateIssued)
            .ThenByDescending(q => q.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return (items, totalCount);
    }

    public async Task<(IReadOnlyList<Quotation> Items, int TotalCount)> GetPagedByCustomerAsync(
        int customerId,
        QuotationStatus? statusFilter,
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        if (page < 1) page = 1;
        if (pageSize < 1) pageSize = 10;

        var query = _context.Quotations
            .Where(q => q.CustomerId == customerId && q.Status != QuotationStatus.Draft);

        if (statusFilter.HasValue)
        {
            query = query.Where(q => q.Status == statusFilter.Value);
        }

        var totalCount = await query.CountAsync(ct);

        var items = await query
            .OrderByDescending(q => q.DateIssued)
            .ThenByDescending(q => q.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return (items, totalCount);
    }

    public async Task<Quotation?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        return await _context.Quotations
            .Include(q => q.Customer)
            .Include(q => q.QuotationRequest)
            .Include(q => q.LineItems)
            .Include(q => q.AdditionalCharges)
            .Include(q => q.Discounts)
            .FirstOrDefaultAsync(q => q.Id == id, ct);
    }

    public async Task<Quotation?> GetByIdForCustomerAsync(
        int id,
        int customerId,
        CancellationToken ct = default)
    {
        return await _context.Quotations
            .Include(q => q.Customer)
            .Include(q => q.QuotationRequest)
            .Include(q => q.LineItems)
            .Include(q => q.AdditionalCharges)
            .Include(q => q.Discounts)
            .FirstOrDefaultAsync(q => q.Id == id && q.CustomerId == customerId, ct);
    }

    public async Task<IReadOnlyDictionary<int, string>> GetQuotationNumbersByRequestIdsAsync(
        IEnumerable<int> requestIds,
        CancellationToken ct = default)
    {
        var ids = requestIds.Distinct().ToList();
        if (ids.Count == 0)
        {
            return new Dictionary<int, string>();
        }

        var rows = await _context.Quotations
            .Where(q => q.QuotationRequestId != null && ids.Contains(q.QuotationRequestId.Value))
            .OrderByDescending(q => q.DateIssued)
            .ThenByDescending(q => q.Id)
            .Select(q => new { RequestId = q.QuotationRequestId!.Value, q.QuotationNumber })
            .ToListAsync(ct);

        return rows
            .GroupBy(r => r.RequestId)
            .ToDictionary(g => g.Key, g => g.First().QuotationNumber);
    }

    public async Task AddAsync(Quotation quotation, CancellationToken ct = default)
    {
        _context.Quotations.Add(quotation);
        await _context.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(Quotation quotation, CancellationToken ct = default)
    {
        await _context.SaveChangesAsync(ct);
    }
}
