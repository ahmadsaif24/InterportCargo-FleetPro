using InterportCargo.BusinessLogic.Entities;
using InterportCargo.BusinessLogic.Utils;

namespace InterportCargo.BusinessLogic.Services;

public record DiscountSuggestion(string Description, decimal Amount, decimal Percentage, string Reason);

public class DiscountSuggestionService
{
    private const decimal QuarantineOrFumigationDiscountRate = 0.025m;
    private const decimal QuarantineAndFumigationDiscountRate = 0.05m;
    private const decimal LargeQuarantineAndFumigationDiscountRate = 0.10m;

    public Task<IReadOnlyList<DiscountSuggestion>> GetSuggestionsAsync(
        Quotation quotation,
        CancellationToken ct = default)
    {
        _ = ct;
        var suggestions = new List<DiscountSuggestion>();
        var request = quotation.QuotationRequest;

        if (request is null)
        {
            return Task.FromResult<IReadOnlyList<DiscountSuggestion>>(suggestions);
        }

        var discountRate = GetEligibleDiscountRate(request);
        if (discountRate <= 0)
        {
            return Task.FromResult<IReadOnlyList<DiscountSuggestion>>(suggestions);
        }

        var amount = Math.Round(GetDiscountBase(quotation) * discountRate, 2, MidpointRounding.AwayFromZero);

        suggestions.Add(new DiscountSuggestion(
            "Quantity Discount",
            amount,
            discountRate,
            BuildReason(request, discountRate)));

        return Task.FromResult<IReadOnlyList<DiscountSuggestion>>(suggestions);
    }

    public static decimal GetEligibleDiscountRate(QuotationRequest request)
    {
        var hasQuarantineAndFumigation = request.RequiresQuarantine && request.RequiresFumigation;
        var hasQuarantineOrFumigation = request.RequiresQuarantine || request.RequiresFumigation;

        if (request.NumberOfContainers > 10 && hasQuarantineAndFumigation)
        {
            return LargeQuarantineAndFumigationDiscountRate;
        }

        if (request.NumberOfContainers > 5 && hasQuarantineAndFumigation)
        {
            return QuarantineAndFumigationDiscountRate;
        }

        if (request.NumberOfContainers > 5 && hasQuarantineOrFumigation)
        {
            return QuarantineOrFumigationDiscountRate;
        }

        return 0;
    }

    private static decimal GetDiscountBase(Quotation quotation)
    {
        var storedBase = quotation.Subtotal + quotation.AdditionalChargesTotal;
        if (storedBase > 0)
        {
            return storedBase;
        }

        var lineItemsTotal = quotation.LineItems.Sum(item =>
            item.LineTotal > 0
                ? item.LineTotal
                : Math.Round(item.Quantity * item.UnitPrice, 2, MidpointRounding.AwayFromZero));
        var rateScheduleTotal = RateSchedule.ComputeSubtotal(quotation.TwentyFootCount, quotation.FortyFootCount);
        var gst = Math.Round(rateScheduleTotal * QuotationTotals.GstRate, 2, MidpointRounding.AwayFromZero);
        var additionalCharges = quotation.AdditionalCharges.Sum(charge => charge.Amount);

        return lineItemsTotal + rateScheduleTotal + gst + additionalCharges;
    }

    private static string BuildReason(QuotationRequest request, decimal discountRate)
    {
        var percentage = discountRate.ToString("P1").Replace(".0", string.Empty);
        var requirements = request.RequiresQuarantine && request.RequiresFumigation
            ? "quarantine and fumigation"
            : request.RequiresQuarantine
                ? "quarantine"
                : "fumigation";

        return $"{request.NumberOfContainers} containers with {requirements} required - {percentage} discount available.";
    }
}
