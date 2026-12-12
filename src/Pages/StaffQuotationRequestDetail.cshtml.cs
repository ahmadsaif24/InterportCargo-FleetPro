using InterportCargo.BusinessLogic.Entities;
using InterportCargo.BusinessLogic.Services;
using InterportCargo.DataAccess.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace InterportCargo.Pages
{
    public class StaffQuotationRequestDetailModel : PageModel
    {
        private readonly IQuotationRequestRepository _quotationRequests;
        private readonly IQuotationRepository _quotations;

        public StaffQuotationRequestDetailModel(
            IQuotationRequestRepository quotationRequests,
            IQuotationRepository quotations)
        {
            _quotationRequests = quotationRequests;
            _quotations = quotations;
        }

        public QuotationRequest? QuotationRequest { get; private set; }

        [BindProperty]
        public string? RejectionMessage { get; set; }

        public async Task<IActionResult> OnGetAsync(int id, CancellationToken ct)
        {
            var accessResult = EnsureQuotationOfficer();

            if (accessResult is not null)
            {
                return accessResult;
            }

            QuotationRequest = await _quotationRequests.GetByIdForStaffAsync(id, ct);

            if (QuotationRequest is null)
            {
                return NotFound();
            }

            RejectionMessage = QuotationRequest.RejectionMessage;

            return Page();
        }

        public async Task<IActionResult> OnPostAcceptAsync(int id, CancellationToken ct)
        {
            var accessResult = EnsureQuotationOfficer();

            if (accessResult is not null)
            {
                return accessResult;
            }

            var request = await _quotationRequests.GetByIdForStaffAsync(id, ct);

            if (request is null)
            {
                return NotFound();
            }

            request.Status = QuotationRequestStatus.Accepted;
            request.RejectionMessage = null;
            request.ReviewedAt = DateTime.Now;
            request.ReviewedByStaffName = GetStaffName();

            await _quotationRequests.UpdateAsync(request, ct);

            var draft = QuotationBuilder.CreateDraft(request, DateTime.Now);
            await _quotations.AddAsync(draft, ct);

            TempData["SuccessMessage"] =
                $"Quotation request {request.RequestID} accepted. Draft quotation {draft.QuotationNumber} ready to prepare.";

            return RedirectToPage("/PrepareQuotation", new { id = draft.Id });
        }

        public async Task<IActionResult> OnPostRejectAsync(int id, CancellationToken ct)
        {
            var accessResult = EnsureQuotationOfficer();

            if (accessResult is not null)
            {
                return accessResult;
            }

            var request = await _quotationRequests.GetByIdForStaffAsync(id, ct);

            if (request is null)
            {
                return NotFound();
            }

            if (string.IsNullOrWhiteSpace(RejectionMessage))
            {
                QuotationRequest = request;
                ModelState.AddModelError(nameof(RejectionMessage), "Rejection message is required.");
                return Page();
            }

            request.Status = QuotationRequestStatus.Rejected;
            request.RejectionMessage = RejectionMessage.Trim();
            request.ReviewedAt = DateTime.Now;
            request.ReviewedByStaffName = GetStaffName();

            await _quotationRequests.UpdateAsync(request, ct);

            TempData["SuccessMessage"] = $"Quotation request {request.RequestID} rejected. The customer will see your message.";

            return RedirectToPage("/StaffDashboard");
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

            if (request.IsImport) values.Add("Import");
            if (request.IsExport) values.Add("Export");
            if (request.RequiresPacking) values.Add("Packing");
            if (request.RequiresUnpacking) values.Add("Unpacking");
            if (request.RequiresQuarantine) values.Add("Quarantine");
            if (request.RequiresFumigation) values.Add("Fumigation");

            return values.Any()
                ? string.Join(", ", values)
                : "Not specified";
        }

        private IActionResult? EnsureQuotationOfficer()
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

            return null;
        }

        private string GetStaffName()
        {
            var firstName = HttpContext.Session.GetString("StaffFirstName");
            var lastName = HttpContext.Session.GetString("StaffLastName");

            var staffName = string.Join(" ", new[] { firstName, lastName }
                .Where(name => !string.IsNullOrWhiteSpace(name)));

            return string.IsNullOrWhiteSpace(staffName)
                ? "Quotation Officer"
                : staffName;
        }
    }
}
