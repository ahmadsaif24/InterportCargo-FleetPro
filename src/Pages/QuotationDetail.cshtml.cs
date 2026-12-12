using InterportCargo.BusinessLogic.Entities;
using InterportCargo.DataAccess.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace InterportCargo.Pages
{
    public class QuotationDetailModel : PageModel
    {
        private readonly IQuotationRepository _quotations;

        public QuotationDetailModel(IQuotationRepository quotations)
        {
            _quotations = quotations;
        }

        public Quotation? Quotation { get; private set; }

        public async Task<IActionResult> OnGetAsync(int id, CancellationToken ct)
        {
            var userRole = HttpContext.Session.GetString("UserRole");

            if (userRole is null)
            {
                return RedirectToPage("/EmployeeLogin");
            }

            if (!QuotationsModel.IsQuotationOfficer(userRole))
            {
                return RedirectToPage("/StaffDashboard");
            }

            Quotation = await _quotations.GetByIdAsync(id, ct);

            if (Quotation is null)
            {
                return NotFound();
            }

            if (Quotation.Status == QuotationStatus.Draft)
            {
                return RedirectToPage("/PrepareQuotation", new { id });
            }

            return Page();
        }
    }
}
