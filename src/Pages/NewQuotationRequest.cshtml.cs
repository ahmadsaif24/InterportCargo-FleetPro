using InterportCargo.BusinessLogic.Entities;
using InterportCargo.DataAccess.Data;
using InterportCargo.DataAccess.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace InterportCargo.Pages
{
    public class NewQuotationRequestModel : PageModel
    {
        private readonly InterportCargoDbContext _context;
        private readonly IQuotationRequestRepository _quotationRequests;

        public NewQuotationRequestModel(
            InterportCargoDbContext context,
            IQuotationRequestRepository quotationRequests)
        {
            _context = context;
            _quotationRequests = quotationRequests;
        }

        [BindProperty(SupportsGet = true)]
        public int? Id { get; set; }

        [BindProperty(SupportsGet = true)]
        public string Mode { get; set; } = "create";

        public bool IsViewOnly =>
            string.Equals(Mode, "view", StringComparison.OrdinalIgnoreCase);

        public bool IsEditMode =>
            Id.HasValue && string.Equals(Mode, "edit", StringComparison.OrdinalIgnoreCase);

        [BindProperty]
        public QuotationRequestInput Input { get; set; } = new();

        public async Task<IActionResult> OnGetAsync(CancellationToken ct)
        {
            var customerId = HttpContext.Session.GetInt32("CustomerId");

            if (HttpContext.Session.GetString("UserRole") != "Customer" || customerId is null)
            {
                return RedirectToPage("/CustomerLogin");
            }

            if (Id.HasValue)
            {
                var existingRequest = await _quotationRequests.GetByIdForCustomerAsync(
                    Id.Value,
                    customerId.Value,
                    ct);

                if (existingRequest is null)
                {
                    return RedirectToPage("/QuotationRequests");
                }

                Input = QuotationRequestInput.FromEntity(existingRequest);
                return Page();
            }

            var customer = await _context.Customers
                .FirstOrDefaultAsync(c => c.Id == customerId.Value, ct);

            if (customer is null)
            {
                return RedirectToPage("/CustomerLogin");
            }

            Input = QuotationRequestInput.FromCustomer(customer);
            Input.NumberOfContainers = 1;

            return Page();
        }

        public async Task<IActionResult> OnPostSaveDraftAsync(CancellationToken ct)
        {
            return await SaveRequestAsync(QuotationRequestStatus.NotSubmitted, ct);
        }

        public async Task<IActionResult> OnPostSubmitAsync(CancellationToken ct)
        {
            if (!ModelState.IsValid)
            {
                await ReloadCustomerDisplayDetailsAsync(ct);
                return Page();
            }

            return await SaveRequestAsync(QuotationRequestStatus.PendingApproval, ct);
        }

        private async Task<IActionResult> SaveRequestAsync(
            QuotationRequestStatus status,
            CancellationToken ct)
        {
            var customerId = HttpContext.Session.GetInt32("CustomerId");

            if (HttpContext.Session.GetString("UserRole") != "Customer" || customerId is null)
            {
                return RedirectToPage("/CustomerLogin");
            }

            var customer = await _context.Customers
                .FirstOrDefaultAsync(c => c.Id == customerId.Value, ct);

            if (customer is null)
            {
                return RedirectToPage("/CustomerLogin");
            }

            QuotationRequest? request;

            if (Id.HasValue)
            {
                request = await _quotationRequests.GetByIdForCustomerAsync(
                    Id.Value,
                    customer.Id,
                    ct);

                if (request is null)
                {
                    return RedirectToPage("/QuotationRequests");
                }

                if (request.Status != QuotationRequestStatus.NotSubmitted)
                {
                    return RedirectToPage("/QuotationRequests");
                }
            }
            else
            {
                request = new QuotationRequest
                {
                    RequestID = await GenerateRequestIdAsync(customer.Id, ct),
                    CustomerId = customer.Id,
                    CreatedAt = DateTime.Now
                };
            }

            request.SourceLocation = Input.SourceLocation?.Trim() ?? string.Empty;
            request.DestinationLocation = Input.DestinationLocation?.Trim() ?? string.Empty;
            request.NumberOfContainers = Input.NumberOfContainers;
            request.PackageNature = Input.PackageNature?.Trim() ?? string.Empty;

            request.IsImport = Input.IsImport;
            request.IsExport = Input.IsExport;
            request.RequiresPacking = Input.RequiresPacking;
            request.RequiresUnpacking = Input.RequiresUnpacking;
            request.RequiresQuarantine = Input.RequiresQuarantine;
            request.RequiresFumigation = Input.RequiresFumigation;

            request.SpecialRequirements = Input.SpecialRequirements?.Trim();
            request.Status = status;

            try
            {
                if (request.Id == 0)
                {
                    await _quotationRequests.AddAsync(request, ct);
                }
                else
                {
                    await _quotationRequests.UpdateAsync(request, ct);
                }

                TempData["SuccessMessage"] = status == QuotationRequestStatus.NotSubmitted
                    ? "Quotation request draft saved successfully."
                    : "Quotation request submitted successfully.";

                return RedirectToPage("/QuotationRequests");
            }
            catch
            {
                await ReloadCustomerDisplayDetailsAsync(ct);
                ModelState.AddModelError(string.Empty, "Something went wrong while saving the quotation request. Please try again.");
                return Page();
            }
        }

        private async Task ReloadCustomerDisplayDetailsAsync(CancellationToken ct)
        {
            var customerId = HttpContext.Session.GetInt32("CustomerId");

            if (customerId is null)
            {
                return;
            }

            var customer = await _context.Customers
                .FirstOrDefaultAsync(c => c.Id == customerId.Value, ct);

            if (customer is null)
            {
                return;
            }

            Input.CustomerName = $"{customer.FirstName} {customer.FamilyName}".Trim();
            Input.CompanyName = customer.CompanyName;
            Input.CustomerEmail = customer.Email;
            Input.PhoneNumber = customer.PhoneNumber;
        }

        private async Task<string> GenerateRequestIdAsync(int customerId, CancellationToken ct)
        {
            var existingRequestCount = await _context.QuotationRequests
                .CountAsync(q => q.CustomerId == customerId, ct);

            var nextNumber = existingRequestCount + 1;

            return $"QR{customerId}{nextNumber:D3}";
        }

        public class QuotationRequestInput
        {
            public string CustomerName { get; set; } = string.Empty;

            public string? CompanyName { get; set; }

            public string CustomerEmail { get; set; } = string.Empty;

            public string? PhoneNumber { get; set; }

            [Required(ErrorMessage = "Source location is required.")]
            public string? SourceLocation { get; set; }

            [Required(ErrorMessage = "Destination location is required.")]
            public string? DestinationLocation { get; set; }

            [Range(1, 100, ErrorMessage = "Number of containers must be at least 1.")]
            public int NumberOfContainers { get; set; } = 1;

            [Required(ErrorMessage = "Nature of package is required.")]
            public string? PackageNature { get; set; }

            public bool IsImport { get; set; }

            public bool IsExport { get; set; }

            public bool RequiresPacking { get; set; }

            public bool RequiresUnpacking { get; set; }

            public bool RequiresQuarantine { get; set; }

            public bool RequiresFumigation { get; set; }

            public string? SpecialRequirements { get; set; }

            public QuotationRequestStatus Status { get; set; }

            public string? RejectionMessage { get; set; }

            public static QuotationRequestInput FromCustomer(Customer customer)
            {
                return new QuotationRequestInput
                {
                    CustomerName = $"{customer.FirstName} {customer.FamilyName}".Trim(),
                    CompanyName = customer.CompanyName,
                    CustomerEmail = customer.Email,
                    PhoneNumber = customer.PhoneNumber
                };
            }

            public static QuotationRequestInput FromEntity(QuotationRequest request)
            {
                var customer = request.Customer;

                return new QuotationRequestInput
                {
                    CustomerName = customer is null
                        ? string.Empty
                        : $"{customer.FirstName} {customer.FamilyName}".Trim(),

                    CompanyName = customer?.CompanyName,
                    CustomerEmail = customer?.Email ?? string.Empty,
                    PhoneNumber = customer?.PhoneNumber,

                    SourceLocation = request.SourceLocation,
                    DestinationLocation = request.DestinationLocation,
                    NumberOfContainers = request.NumberOfContainers,
                    PackageNature = request.PackageNature,

                    IsImport = request.IsImport,
                    IsExport = request.IsExport,
                    RequiresPacking = request.RequiresPacking,
                    RequiresUnpacking = request.RequiresUnpacking,
                    RequiresQuarantine = request.RequiresQuarantine,
                    RequiresFumigation = request.RequiresFumigation,

                    SpecialRequirements = request.SpecialRequirements,
                    Status = request.Status,
                    RejectionMessage = request.RejectionMessage
                };
            }
        }
    }
}
