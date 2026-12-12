using InterportCargo.BusinessLogic.Entities;

namespace InterportCargo.BusinessLogic.Services;

public static class QuotationBuilder
{
    public static Quotation CreateDraft(QuotationRequest request, DateTime issuedAt)
    {
        return new Quotation
        {
            QuotationNumber = BuildQuotationNumber(issuedAt),
            CustomerId = request.CustomerId,
            QuotationRequestId = request.Id,
            DateIssued = issuedAt,
            Status = QuotationStatus.Draft,
            TwentyFootCount = 0,
            FortyFootCount = 0,
            Scope = DescribeNatureOfJob(request),
            Subtotal = 0,
            AdditionalChargesTotal = 0,
            DiscountTotal = 0,
            Total = 0,
            LineItems = new List<QuotationLineItem>(),
            AdditionalCharges = new List<QuotationAdditionalCharge>(),
            Discounts = new List<QuotationDiscount>()
        };
    }

    private static string BuildQuotationNumber(DateTime issuedAt)
    {
        var suffix = Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
        return $"QN-{issuedAt:yyyyMMdd}-{suffix}";
    }

    private static string DescribeNatureOfJob(QuotationRequest request)
    {
        var values = new List<string>();
        if (request.IsImport) values.Add("Import");
        if (request.IsExport) values.Add("Export");
        if (request.RequiresPacking) values.Add("Packing");
        if (request.RequiresUnpacking) values.Add("Unpacking");
        if (request.RequiresQuarantine) values.Add("Quarantine");
        if (request.RequiresFumigation) values.Add("Fumigation");
        return values.Count > 0 ? string.Join(", ", values) : "Not specified";
    }
}
