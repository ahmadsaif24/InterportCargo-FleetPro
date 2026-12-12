using InterportCargo.BusinessLogic.Entities;
using InterportCargo.BusinessLogic.Utils;

namespace InterportCargo.BusinessLogic.Services;

public static class QuotationTotals
{
    public const decimal GstRate = 0.10m;

    public static void Recalculate(Quotation quotation)
    {
        foreach (var line in quotation.LineItems)
        {
            line.LineTotal = Math.Round(line.UnitPrice * line.Quantity, 2, MidpointRounding.AwayFromZero);
        }

        var lineItemsTotal = quotation.LineItems.Sum(item => item.LineTotal);
        var rateScheduleTotal = RateSchedule.ComputeSubtotal(quotation.TwentyFootCount, quotation.FortyFootCount);
        var gst = Math.Round(rateScheduleTotal * GstRate, 2, MidpointRounding.AwayFromZero);
        var subtotal = lineItemsTotal + rateScheduleTotal + gst;
        var additionalCharges = quotation.AdditionalCharges.Sum(charge => charge.Amount);
        var discounts = quotation.Discounts.Sum(discount => discount.Amount);

        quotation.Subtotal = subtotal;
        quotation.AdditionalChargesTotal = additionalCharges;
        quotation.DiscountTotal = discounts;
        quotation.GstAmount = gst;
        quotation.Total = Math.Max(0, subtotal + additionalCharges - discounts);
    }
}
