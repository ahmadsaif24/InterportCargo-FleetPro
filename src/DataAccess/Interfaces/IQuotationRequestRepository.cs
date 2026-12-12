using InterportCargo.BusinessLogic.Entities;

namespace InterportCargo.DataAccess.Interfaces;

public interface IQuotationRequestRepository
{
    Task<(IReadOnlyList<QuotationRequest> Items, int TotalCount)> GetPagedByCustomerAsync(
        int customerId,
        QuotationRequestStatus? status,
        int page,
        int pageSize,
        CancellationToken ct = default);

    Task<QuotationRequest?> GetByIdForCustomerAsync(
        int id,
        int customerId,
        CancellationToken ct = default);

    Task<(IReadOnlyList<QuotationRequest> Items, int TotalCount)> GetPagedForStaffAsync(
        QuotationRequestStatus? status,
        int page,
        int pageSize,
        CancellationToken ct = default);

    Task<QuotationRequest?> GetByIdForStaffAsync(
        int id,
        CancellationToken ct = default);

    Task<IReadOnlyList<QuotationRequest>> GetRejectedMessagesByCustomerAsync(
        int customerId,
        int count,
        CancellationToken ct = default);

    Task AddAsync(
        QuotationRequest request,
        CancellationToken ct = default);

    Task UpdateAsync(
        QuotationRequest request,
        CancellationToken ct = default);
}
