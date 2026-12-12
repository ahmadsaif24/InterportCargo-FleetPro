using InterportCargo.BusinessLogic.Entities;

namespace InterportCargo.DataAccess.Interfaces;

public interface IQuotationRepository
{
    Task<(IReadOnlyList<Quotation> Items, int TotalCount)> GetPagedAsync(
        QuotationStatus? statusFilter,
        int page,
        int pageSize,
        CancellationToken ct = default);

    Task<(IReadOnlyList<Quotation> Items, int TotalCount)> GetPagedByCustomerAsync(
        int customerId,
        QuotationStatus? statusFilter,
        int page,
        int pageSize,
        CancellationToken ct = default);

    Task<Quotation?> GetByIdAsync(int id, CancellationToken ct = default);

    Task<Quotation?> GetByIdForCustomerAsync(
        int id,
        int customerId,
        CancellationToken ct = default);

    Task<IReadOnlyDictionary<int, string>> GetQuotationNumbersByRequestIdsAsync(
        IEnumerable<int> requestIds,
        CancellationToken ct = default);

    Task AddAsync(Quotation quotation, CancellationToken ct = default);

    Task UpdateAsync(Quotation quotation, CancellationToken ct = default);
}
