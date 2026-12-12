using InterportCargo.BusinessLogic.Entities;
using InterportCargo.DataAccess.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace InterportCargo.Pages
{
    public class QuotationsModel : PageModel
    {
        public const int PageSize = 10;

        private readonly IQuotationRepository _quotations;

        public QuotationsModel(IQuotationRepository quotations)
        {
            _quotations = quotations;
        }

        [BindProperty(SupportsGet = true)]
        public QuotationStatus? Status { get; set; }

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

            if (userRole is null)
            {
                return RedirectToPage("/EmployeeLogin");
            }

            if (!IsQuotationOfficer(userRole))
            {
                return RedirectToPage("/StaffDashboard");
            }

            if (CurrentPage < 1) CurrentPage = 1;

            var (items, total) = await _quotations.GetPagedAsync(Status, CurrentPage, PageSize, ct);
            Items = items;
            TotalCount = total;

            return Page();
        }

        public static bool IsQuotationOfficer(string? role) =>
            !string.IsNullOrWhiteSpace(role) &&
            (string.Equals(role, "Quotation Officer", StringComparison.OrdinalIgnoreCase)
             || role.Contains("Quotation", StringComparison.OrdinalIgnoreCase));
    }
}
