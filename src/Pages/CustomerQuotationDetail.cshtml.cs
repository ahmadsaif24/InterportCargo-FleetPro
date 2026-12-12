using InterportCargo.BusinessLogic.Entities;
using InterportCargo.DataAccess.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace InterportCargo.Pages
{
    public class CustomerQuotationDetailModel : PageModel
    {
        private readonly IQuotationRepository _quotations;

        public CustomerQuotationDetailModel(IQuotationRepository quotations)
        {
            _quotations = quotations;
        }

        public Quotation? Quotation { get; private set; }

        [BindProperty]
        public string? ResponseMessage { get; set; }

        public async Task<IActionResult> OnGetAsync(int id, CancellationToken ct)
        {
            var (access, customerId) = EnsureCustomer();
            if (access is not null) return access;

            var quotation = await _quotations.GetByIdForCustomerAsync(id, customerId!.Value, ct);
            if (quotation is null || quotation.Status == QuotationStatus.Draft)
            {
                return NotFound();
            }

            Quotation = quotation;
            ResponseMessage = quotation.CustomerResponseMessage;
            return Page();
        }

        public async Task<IActionResult> OnPostAcceptAsync(int id, CancellationToken ct)
        {
            var (access, customerId) = EnsureCustomer();
            if (access is not null) return access;

            var quotation = await _quotations.GetByIdForCustomerAsync(id, customerId!.Value, ct);
            if (quotation is null || quotation.Status == QuotationStatus.Draft)
            {
                return NotFound();
            }

            if (quotation.Status != QuotationStatus.Pending)
            {
                Quotation = quotation;
                return Page();
            }

            quotation.Status = QuotationStatus.Accepted;
            quotation.CustomerResponseMessage = string.IsNullOrWhiteSpace(ResponseMessage)
                ? null
                : ResponseMessage.Trim();
            quotation.RespondedAt = DateTime.Now;

            await _quotations.UpdateAsync(quotation, ct);

            TempData["SuccessMessage"] = $"Quotation {quotation.QuotationNumber} accepted. The quotation officer has been notified.";
            return RedirectToPage(new { id });
        }

        public async Task<IActionResult> OnPostRejectAsync(int id, CancellationToken ct)
        {
            var (access, customerId) = EnsureCustomer();
            if (access is not null) return access;

            var quotation = await _quotations.GetByIdForCustomerAsync(id, customerId!.Value, ct);
            if (quotation is null || quotation.Status == QuotationStatus.Draft)
            {
                return NotFound();
            }

            if (quotation.Status != QuotationStatus.Pending)
            {
                Quotation = quotation;
                return Page();
            }

            if (string.IsNullOrWhiteSpace(ResponseMessage))
            {
                Quotation = quotation;
                ModelState.AddModelError(nameof(ResponseMessage), "A message is required when rejecting a quotation.");
                return Page();
            }

            quotation.Status = QuotationStatus.Rejected;
            quotation.CustomerResponseMessage = ResponseMessage.Trim();
            quotation.RespondedAt = DateTime.Now;

            await _quotations.UpdateAsync(quotation, ct);

            TempData["SuccessMessage"] = $"Quotation {quotation.QuotationNumber} rejected. The quotation officer will see your message.";
            return RedirectToPage("/CustomerQuotations");
        }

        private (IActionResult? Access, int? CustomerId) EnsureCustomer()
        {
            var userRole = HttpContext.Session.GetString("UserRole");
            var customerId = HttpContext.Session.GetInt32("CustomerId");

            if (userRole != "Customer" || customerId is null)
            {
                return (RedirectToPage("/CustomerLogin"), null);
            }

            return (null, customerId);
        }
    }
}
