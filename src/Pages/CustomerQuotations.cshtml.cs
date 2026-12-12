using InterportCargo.BusinessLogic.Entities;
using InterportCargo.DataAccess.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace InterportCargo.Pages
{
    public class CustomerQuotationsModel : PageModel
    {
        public const int PageSize = 10;

        private readonly IQuotationRepository _quotations;

        public CustomerQuotationsModel(IQuotationRepository quotations)
        {
            _quotations = quotations;
        }

        [BindProperty(SupportsGet = true, Name = "status")]
        public string StatusFilter { get; set; } = "all";

        [BindProperty(SupportsGet = true, Name = "p")]
        public int CurrentPage { get; set; } = 1;

        public IReadOnlyList<Quotation> Items { get; private set; } = Array.Empty<Quotation>();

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

            var (items, totalCount) = await _quotations.GetPagedByCustomerAsync(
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

                (items, totalCount) = await _quotations.GetPagedByCustomerAsync(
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

        private static QuotationStatus? GetStatusFromFilter(string statusFilter)
        {
            return statusFilter switch
            {
                "pending" => QuotationStatus.Pending,
                "accepted" => QuotationStatus.Accepted,
                "rejected" => QuotationStatus.Rejected,
                _ => null
            };
        }

        public static string GetStatusLabel(QuotationStatus status)
        {
            return status switch
            {
                QuotationStatus.Pending => "Pending",
                QuotationStatus.Accepted => "Accepted",
                QuotationStatus.Rejected => "Rejected",
                QuotationStatus.Draft => "Draft",
                _ => status.ToString()
            };
        }

        public static string GetStatusCssClass(QuotationStatus status)
        {
            return status switch
            {
                QuotationStatus.Pending => "pending",
                QuotationStatus.Accepted => "accepted",
                QuotationStatus.Rejected => "rejected",
                QuotationStatus.Draft => "not-submitted",
                _ => status.ToString().ToLowerInvariant()
            };
        }
    }
}
