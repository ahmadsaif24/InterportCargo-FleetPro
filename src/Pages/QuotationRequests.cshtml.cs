using InterportCargo.BusinessLogic.Entities;
using InterportCargo.DataAccess.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace InterportCargo.Pages
{
    public class QuotationRequestsModel : PageModel
    {
        public const int PageSize = 10;

        private readonly IQuotationRequestRepository _quotationRequests;

        public QuotationRequestsModel(IQuotationRequestRepository quotationRequests)
        {
            _quotationRequests = quotationRequests;
        }

        [BindProperty(SupportsGet = true, Name = "status")]
        public string StatusFilter { get; set; } = "all";

        [BindProperty(SupportsGet = true, Name = "p")]
        public int CurrentPage { get; set; } = 1;

        public IReadOnlyList<QuotationRequest> Items { get; private set; } = Array.Empty<QuotationRequest>();

        public int TotalCount { get; private set; }

        public int TotalPages =>
            TotalCount == 0 ? 1 : (int)Math.Ceiling(TotalCount / (double)PageSize);

        public int RangeStart =>
            TotalCount == 0 ? 0 : ((CurrentPage - 1) * PageSize) + 1;

        public int RangeEnd =>
            Math.Min(CurrentPage * PageSize, TotalCount);

        public async Task<IActionResult> OnGetAsync(CancellationToken ct)
        {
            var userRole = HttpContext.Session.GetString("UserRole");
            var customerId = HttpContext.Session.GetInt32("CustomerId");

            if (userRole != "Customer" || customerId is null)
            {
                return RedirectToPage("/CustomerLogin");
            }

            if (CurrentPage < 1)
            {
                CurrentPage = 1;
            }

            StatusFilter = string.IsNullOrWhiteSpace(StatusFilter)
                ? "all"
                : StatusFilter.Trim().ToLowerInvariant();

            var status = GetStatusFromFilter(StatusFilter);

            var (items, totalCount) = await _quotationRequests.GetPagedByCustomerAsync(
                customerId.Value,
                status,
                CurrentPage,
                PageSize,
                ct);

            Items = items;
            TotalCount = totalCount;

            if (CurrentPage > TotalPages)
            {
                CurrentPage = TotalPages;

                (items, totalCount) = await _quotationRequests.GetPagedByCustomerAsync(
                    customerId.Value,
                    status,
                    CurrentPage,
                    PageSize,
                    ct);

                Items = items;
                TotalCount = totalCount;
            }

            return Page();
        }

        private static QuotationRequestStatus? GetStatusFromFilter(string statusFilter)
        {
            return statusFilter switch
            {
                "draft" => QuotationRequestStatus.NotSubmitted,
                "pending" => QuotationRequestStatus.PendingApproval,
                "accepted" => QuotationRequestStatus.Accepted,
                "rejected" => QuotationRequestStatus.Rejected,
                _ => null
            };
        }

        public static string GetStatusLabel(QuotationRequestStatus status)
        {
            return status switch
            {
                QuotationRequestStatus.NotSubmitted => "Not Submitted",
                QuotationRequestStatus.PendingApproval => "Pending Approval",
                QuotationRequestStatus.Accepted => "Accepted",
                QuotationRequestStatus.Rejected => "Rejected",
                _ => status.ToString()
            };
        }

        public static string GetStatusCssClass(QuotationRequestStatus status)
        {
            return status switch
            {
                QuotationRequestStatus.NotSubmitted => "not-submitted",
                QuotationRequestStatus.PendingApproval => "pending",
                QuotationRequestStatus.Accepted => "accepted",
                QuotationRequestStatus.Rejected => "rejected",
                _ => status.ToString().ToLowerInvariant()
            };
        }

        public static string GetNatureOfJob(QuotationRequest request)
        {
            var values = new List<string>();

            if (request.IsImport)
            {
                values.Add("Import");
            }

            if (request.IsExport)
            {
                values.Add("Export");
            }

            if (request.RequiresPacking)
            {
                values.Add("Packing");
            }

            if (request.RequiresUnpacking)
            {
                values.Add("Unpacking");
            }

            if (request.RequiresQuarantine)
            {
                values.Add("Quarantine");
            }

            if (request.RequiresFumigation)
            {
                values.Add("Fumigation");
            }

            return values.Any()
                ? string.Join(", ", values)
                : "Not specified";
        }
    }
}