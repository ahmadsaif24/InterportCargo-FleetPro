using System.ComponentModel.DataAnnotations;
using InterportCargo.BusinessLogic.Entities;
using InterportCargo.BusinessLogic.Services;
using InterportCargo.BusinessLogic.Utils;
using InterportCargo.DataAccess.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace InterportCargo.Pages
{
    public class PrepareQuotationModel : PageModel
    {
        private readonly IQuotationRepository _quotations;
        private readonly DiscountSuggestionService _discountSuggestions;

        public PrepareQuotationModel(
            IQuotationRepository quotations,
            DiscountSuggestionService discountSuggestions)
        {
            _quotations = quotations;
            _discountSuggestions = discountSuggestions;
        }

        public Quotation? Quotation { get; private set; }

        [BindProperty]
        public PrepareQuotationInput Input { get; set; } = new();

        public IReadOnlyList<DiscountSuggestion> DiscountSuggestions { get; private set; } = Array.Empty<DiscountSuggestion>();

        public IReadOnlyDictionary<ContainerType, IReadOnlyList<RateScheduleRow>> RateSchedules { get; private set; } =
            new Dictionary<ContainerType, IReadOnlyList<RateScheduleRow>>();

        public async Task<IActionResult> OnGetAsync(int id, CancellationToken ct)
        {
            var access = EnsureQuotationOfficer();
            if (access is not null) return access;

            var quotation = await _quotations.GetByIdAsync(id, ct);
            if (quotation is null) return NotFound();

            if (quotation.Status != QuotationStatus.Draft)
            {
                return RedirectToPage("/QuotationDetail", new { id });
            }

            Quotation = quotation;
            Input = PrepareQuotationInput.FromQuotation(quotation);
            DiscountSuggestions = await _discountSuggestions.GetSuggestionsAsync(quotation, ct);
            RateSchedules = BuildRateScheduleSnapshot();

            return Page();
        }

        public async Task<IActionResult> OnPostSaveDraftAsync(int id, CancellationToken ct)
        {
            return await ApplyAndSaveAsync(id, sendForReview: false, ct);
        }

        public async Task<IActionResult> OnPostSendAsync(int id, CancellationToken ct)
        {
            return await ApplyAndSaveAsync(id, sendForReview: true, ct);
        }

        public IActionResult OnPostCancel()
        {
            var access = EnsureQuotationOfficer();
            if (access is not null) return access;

            return RedirectToPage("/StaffDashboard");
        }

        private async Task<IActionResult> ApplyAndSaveAsync(int id, bool sendForReview, CancellationToken ct)
        {
            var access = EnsureQuotationOfficer();
            if (access is not null) return access;

            var quotation = await _quotations.GetByIdAsync(id, ct);
            if (quotation is null) return NotFound();

            if (quotation.Status != QuotationStatus.Draft)
            {
                return RedirectToPage("/QuotationDetail", new { id });
            }

            Input.Sanitize();

            if (sendForReview)
            {
                var requestedContainers = quotation.QuotationRequest?.NumberOfContainers;
                var allocated = Input.TwentyFootCount + Input.FortyFootCount;

                if (requestedContainers.HasValue && allocated != requestedContainers.Value)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        $"Container counts must add up to {requestedContainers.Value} (the customer requested {requestedContainers.Value}). Currently allocated: {allocated}.");
                }
                else if (!requestedContainers.HasValue && allocated == 0 && Input.LineItems.Count == 0)
                {
                    ModelState.AddModelError(string.Empty, "Add at least one container or line item before sending the quotation.");
                }
            }

            if (!ModelState.IsValid)
            {
                Quotation = quotation;
                DiscountSuggestions = await _discountSuggestions.GetSuggestionsAsync(quotation, ct);
                RateSchedules = BuildRateScheduleSnapshot();
                return Page();
            }

            quotation.TwentyFootCount = Input.TwentyFootCount;
            quotation.FortyFootCount = Input.FortyFootCount;

            quotation.LineItems.Clear();
            foreach (var line in Input.LineItems)
            {
                quotation.LineItems.Add(new QuotationLineItem
                {
                    Description = line.Description!,
                    Quantity = line.Quantity,
                    UnitPrice = line.UnitPrice
                });
            }

            quotation.AdditionalCharges.Clear();
            foreach (var charge in Input.AdditionalCharges)
            {
                quotation.AdditionalCharges.Add(new QuotationAdditionalCharge
                {
                    Description = charge.Description!,
                    Amount = charge.Amount
                });
            }

            quotation.Discounts.Clear();
            foreach (var discount in Input.Discounts)
            {
                quotation.Discounts.Add(new QuotationDiscount
                {
                    Description = discount.Description!,
                    Amount = discount.Amount
                });
            }

            QuotationTotals.Recalculate(quotation);

            if (sendForReview)
            {
                quotation.Status = QuotationStatus.Pending;
            }

            await _quotations.UpdateAsync(quotation, ct);

            if (sendForReview)
            {
                TempData["SuccessMessage"] = $"Quotation {quotation.QuotationNumber} sent to the customer.";
                return RedirectToPage("/QuotationDetail", new { id });
            }

            TempData["SuccessMessage"] = "Draft saved.";
            return RedirectToPage(new { id });
        }

        private static IReadOnlyDictionary<ContainerType, IReadOnlyList<RateScheduleRow>> BuildRateScheduleSnapshot()
        {
            return new Dictionary<ContainerType, IReadOnlyList<RateScheduleRow>>
            {
                [ContainerType.TwentyFoot] = RateSchedule.GetCharges(ContainerType.TwentyFoot)
                    .Select(c => new RateScheduleRow(c.Description, c.UnitPrice)).ToList(),
                [ContainerType.FortyFoot] = RateSchedule.GetCharges(ContainerType.FortyFoot)
                    .Select(c => new RateScheduleRow(c.Description, c.UnitPrice)).ToList()
            };
        }

        private IActionResult? EnsureQuotationOfficer()
        {
            var role = HttpContext.Session.GetString("UserRole");
            if (role is null) return RedirectToPage("/EmployeeLogin");
            if (!QuotationsModel.IsQuotationOfficer(role)) return RedirectToPage("/StaffDashboard");
            return null;
        }

    }

    public record RateScheduleRow(string Description, decimal UnitPrice);

    public class PrepareQuotationInput
    {
        [Range(0, 999, ErrorMessage = "20ft container count must be 0 or more.")]
        public int TwentyFootCount { get; set; }

        [Range(0, 999, ErrorMessage = "40ft container count must be 0 or more.")]
        public int FortyFootCount { get; set; }

        public List<LineItemInput> LineItems { get; set; } = new();

        public List<ChargeInput> AdditionalCharges { get; set; } = new();

        public List<ChargeInput> Discounts { get; set; } = new();

        public void Sanitize()
        {
            LineItems = LineItems
                .Where(l => !string.IsNullOrWhiteSpace(l.Description))
                .Select(l =>
                {
                    l.Description = l.Description!.Trim();
                    if (l.Quantity < 1) l.Quantity = 1;
                    if (l.UnitPrice < 0) l.UnitPrice = 0;
                    return l;
                })
                .ToList();

            AdditionalCharges = AdditionalCharges
                .Where(c => !string.IsNullOrWhiteSpace(c.Description))
                .Select(c =>
                {
                    c.Description = c.Description!.Trim();
                    if (c.Amount < 0) c.Amount = 0;
                    return c;
                })
                .ToList();

            Discounts = Discounts
                .Where(d => !string.IsNullOrWhiteSpace(d.Description))
                .Select(d =>
                {
                    d.Description = d.Description!.Trim();
                    if (d.Amount < 0) d.Amount = 0;
                    return d;
                })
                .ToList();
        }

        public static PrepareQuotationInput FromQuotation(Quotation quotation)
        {
            return new PrepareQuotationInput
            {
                TwentyFootCount = quotation.TwentyFootCount,
                FortyFootCount = quotation.FortyFootCount,
                LineItems = quotation.LineItems
                    .Select(l => new LineItemInput
                    {
                        Description = l.Description,
                        Quantity = l.Quantity,
                        UnitPrice = l.UnitPrice
                    }).ToList(),
                AdditionalCharges = quotation.AdditionalCharges
                    .Select(c => new ChargeInput
                    {
                        Description = c.Description,
                        Amount = c.Amount
                    }).ToList(),
                Discounts = quotation.Discounts
                    .Select(d => new ChargeInput
                    {
                        Description = d.Description,
                        Amount = d.Amount
                    }).ToList()
            };
        }
    }

    public class LineItemInput
    {
        [Required(ErrorMessage = "Description is required.")]
        public string? Description { get; set; }

        [Range(1, 9999, ErrorMessage = "Quantity must be at least 1.")]
        public int Quantity { get; set; } = 1;

        [Range(0, 1_000_000, ErrorMessage = "Rate cannot be negative.")]
        public decimal UnitPrice { get; set; }
    }

    public class ChargeInput
    {
        [Required(ErrorMessage = "Description is required.")]
        public string? Description { get; set; }

        [Range(0, 1_000_000, ErrorMessage = "Amount cannot be negative.")]
        public decimal Amount { get; set; }
    }
}
