using InterportCargo.BusinessLogic.Entities;
using InterportCargo.DataAccess.Data;
using InterportCargo.DataAccess.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace InterportCargo.Pages
{
    public class CustomerDashboardModel : PageModel
    {
        private readonly InterportCargoDbContext _context;
        private readonly IQuotationRequestRepository _quotationRequests;

        public CustomerDashboardModel(
            InterportCargoDbContext context,
            IQuotationRequestRepository quotationRequests)
        {
            _context = context;
            _quotationRequests = quotationRequests;
        }

        public string CustomerName { get; set; } = "Customer";
        public List<DashboardMetric> Metrics { get; set; } = new();
        public List<QuotationRequestOverviewRow> RecentQuotationRequests { get; set; } = new();
        public IReadOnlyList<RejectedRequestMessage> RejectedRequestMessages { get; private set; } = Array.Empty<RejectedRequestMessage>();
        public int PendingApprovalRequestCount { get; set; }
        public List<QuotationOverviewRow> RecentQuotations { get; set; } = new();
        public List<BookingOverviewRow> ActiveBookings { get; set; } = new();
        public List<DeliveryOverviewRow> UpcomingDeliveries { get; set; } = new();

        public async Task<IActionResult> OnGetAsync(CancellationToken ct)
        {
            var userRole = HttpContext.Session.GetString("UserRole");
            var customerName = HttpContext.Session.GetString("CustomerName");

            if (userRole != "Customer")
            {
                return RedirectToPage("/CustomerLogin");
            }

            CustomerName = string.IsNullOrWhiteSpace(customerName)
                ? "Customer"
                : customerName;

            LoadDashboardOverview();

            var customerId = HttpContext.Session.GetInt32("CustomerId");

            if (customerId.HasValue)
            {
                var rejectedRequests = await _quotationRequests.GetRejectedMessagesByCustomerAsync(
                    customerId.Value,
                    3,
                    ct);

                RejectedRequestMessages = rejectedRequests
                    .Select(request => new RejectedRequestMessage(
                        request.Id,
                        request.RequestID,
                        request.RejectionMessage ?? string.Empty,
                        request.ReviewedAt?.ToString("dd/MM/yy") ?? request.CreatedAt.ToString("dd/MM/yy")))
                    .ToList();
            }

            return Page();
        }

        private void LoadDashboardOverview()
        {
            var customerId = HttpContext.Session.GetInt32("CustomerId");

            var quotationRequests = _context.QuotationRequests.AsQueryable();
            var quotations = _context.Quotations.AsQueryable();

            if (customerId.HasValue)
            {
                quotationRequests = quotationRequests.Where(q => q.CustomerId == customerId.Value);
                quotations = quotations.Where(q => q.CustomerId == customerId.Value);
            }
            PendingApprovalRequestCount = quotationRequests
            .Count(q => q.Status == QuotationRequestStatus.PendingApproval);

            var quotationRequestCount = quotationRequests.Count();
            var quotationCount = quotations.Count(q => q.Status != QuotationStatus.Draft);

            Metrics = new List<DashboardMetric>
            {
                new("Quotation requests", quotationRequestCount.ToString(), "request_quote", "View requests"),
                new("Quotations", quotationCount.ToString(), "description", "View quotations"),
                new("Active bookings", "8", "inventory_2", "View bookings"),
                new("Deliveries", "5", "local_shipping", "View deliveries")
            };

            RecentQuotationRequests = quotationRequests
            .OrderByDescending(q => q.CreatedAt)
            .Take(3)
            .Select(q => new QuotationRequestOverviewRow(
                q.Id,
                q.RequestID,
                q.CreatedAt.ToString("dd/MM/yy"),
                q.Status
            ))
            .ToList();

            RecentQuotations = new List<QuotationOverviewRow>
            {
                new("QT100241", "Export", "$3,500"),
                new("QT100242", "Import", "$89,000"),
                new("QT100243", "Storage", "$500")
            };

            ActiveBookings = new List<BookingOverviewRow>
            {
                new("BK098574", "12/04/26", "Export", "Pending Approval"),
                new("BK342981", "10/04/26", "Import", "Processing"),
                new("BK475103", "14/08/25", "Unpack + Inspect", "Confirmed")
            };

            UpcomingDeliveries = new List<DeliveryOverviewRow>
            {
                new("BK098574", "Melbourne, VIC", "28/05/26", "In Progress"),
                new("BK342981", "Sydney, NSW", "-", "Completed"),
                new("BK093148", "Brisbane, QLD", "-", "Completed")
            };
        }

        public static string GetQuotationRequestStatusLabel(QuotationRequestStatus status)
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
        public static string GetQuotationRequestStatusCssClass(QuotationRequestStatus status)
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
        public record DashboardMetric(string Label, string Value, string Icon, string ActionLabel);

        public record QuotationRequestOverviewRow(
            int Id,
            string RequestId,
            string Date,
            QuotationRequestStatus Status);

        public record RejectedRequestMessage(
            int Id,
            string RequestId,
            string Message,
            string Date);

        public record QuotationOverviewRow(
            string QuoteId,
            string JobType,
            string TotalCost);

        public record BookingOverviewRow(
            string BookingId,
            string Date,
            string JobType,
            string Status);

        public record DeliveryOverviewRow(
            string DeliveryId,
            string Location,
            string ExpectedDate,
            string Status);
    }
}
