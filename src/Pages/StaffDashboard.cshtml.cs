using InterportCargo.BusinessLogic.Entities;
using InterportCargo.DataAccess.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;


namespace InterportCargo.Pages
{
   public class StaffDashboardModel : PageModel
   {
       private readonly IQuotationRequestRepository _quotationRequests;
       private readonly IQuotationRepository _quotations;

       public StaffDashboardModel(
           IQuotationRequestRepository quotationRequests,
           IQuotationRepository quotations)
       {
           _quotationRequests = quotationRequests;
           _quotations = quotations;
       }

       public string StaffName { get; set; } = "Staff";
       public List<QuotationRequestRow> PendingValidationRequests { get; set; } = new();
       public List<QuotationRequestRow> ClarificationRequests { get; set; } = new();
       public List<AcceptedQuotationRequestRow> AcceptedRequests { get; set; } = new();


       public int PendingValidationCount => PendingValidationRequests.Count;
       public int ClarificationCount => ClarificationRequests.Count;
       public int AcceptedCount => AcceptedRequests.Count;


       public async Task<IActionResult> OnGetAsync(CancellationToken ct)
       {
           var userRole = HttpContext.Session.GetString("UserRole");
           var staffFirstName = HttpContext.Session.GetString("StaffFirstName");
           var staffLastName = HttpContext.Session.GetString("StaffLastName");


           if (string.IsNullOrWhiteSpace(userRole) || userRole == "Customer")
           {
               return RedirectToPage("/EmployeeLogin");
           }


           StaffName = string.Join(" ", new[] { staffFirstName, staffLastName }
               .Where(name => !string.IsNullOrWhiteSpace(name)));


           if (string.IsNullOrWhiteSpace(StaffName))
           {
               StaffName = "Staff";
           }


           await LoadDashboardDataAsync(ct);


           return Page();
       }


       private async Task LoadDashboardDataAsync(CancellationToken ct)
       {
           var (pendingRequests, _) = await _quotationRequests.GetPagedForStaffAsync(
               QuotationRequestStatus.PendingApproval,
               1,
               10,
               ct);

           var (rejectedRequests, _) = await _quotationRequests.GetPagedForStaffAsync(
               QuotationRequestStatus.Rejected,
               1,
               10,
               ct);

           var (acceptedRequests, _) = await _quotationRequests.GetPagedForStaffAsync(
               QuotationRequestStatus.Accepted,
               1,
               10,
               ct);

           PendingValidationRequests = pendingRequests
               .Select(ToQuotationRequestRow)
               .ToList();

           ClarificationRequests = rejectedRequests
               .Select(ToQuotationRequestRow)
               .ToList();

           var quoteNumbers = await _quotations.GetQuotationNumbersByRequestIdsAsync(
               acceptedRequests.Select(request => request.Id),
               ct);

           AcceptedRequests = acceptedRequests
               .Select(request => new AcceptedQuotationRequestRow(
                   request.Id,
                   request.RequestID,
                   GetCustomerName(request),
                   request.Customer?.CompanyName ?? string.Empty,
                   "Accepted",
                   quoteNumbers.TryGetValue(request.Id, out var quoteNumber)
                       ? quoteNumber
                       : "Pending quote"))
               .ToList();
       }

       private static QuotationRequestRow ToQuotationRequestRow(QuotationRequest request)
       {
           return new QuotationRequestRow(
               request.Id,
               request.RequestID,
               GetCustomerName(request),
               request.Customer?.CompanyName ?? string.Empty,
               GetStatusLabel(request.Status));
       }

       private static string GetCustomerName(QuotationRequest request)
       {
           if (request.Customer is null)
           {
               return "Customer";
           }

           var customerName = $"{request.Customer.FirstName} {request.Customer.FamilyName}".Trim();

           return string.IsNullOrWhiteSpace(customerName)
               ? "Customer"
               : customerName;
       }

       private static string GetStatusLabel(QuotationRequestStatus status)
       {
           return status switch
           {
               QuotationRequestStatus.PendingApproval => "Pending",
               QuotationRequestStatus.Accepted => "Accepted",
               QuotationRequestStatus.Rejected => "Rejected",
               QuotationRequestStatus.NotSubmitted => "Not Submitted",
               _ => status.ToString()
           };
       }

       public record QuotationRequestRow(
           int Id,
           string QuotationRequestId,
           string CustomerName,
           string CompanyName,
           string Status);


       public record AcceptedQuotationRequestRow(
           int Id,
           string QuotationRequestId,
           string CustomerName,
           string CompanyName,
           string Status,
           string QuoteId);
   }
}
