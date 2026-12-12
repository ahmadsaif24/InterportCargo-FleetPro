using InterportCargo.BusinessLogic.Entities;

namespace InterportCargo.BusinessLogic.Utils;

public static class RateSchedule
{
    public const decimal GstRate = 0.10m;

    public static readonly IReadOnlyList<string> ChargeDescriptions = new[]
    {
        "Wharf Booking Fee",
        "Lift On/Lift Off",
        "Fumigation",
        "LCL Delivery Depot",
        "Tailgate Inspection",
        "Storage Fee",
        "Facility Fee",
        "Wharf Inspection"
    };

    private static readonly IReadOnlyDictionary<ContainerType, decimal[]> Rates =
        new Dictionary<ContainerType, decimal[]>
        {
            [ContainerType.TwentyFoot] = new decimal[] { 60, 80, 220, 400, 120, 240, 70, 60 },
            [ContainerType.FortyFoot]  = new decimal[] { 70, 120, 280, 500, 160, 300, 100, 90 }
        };

    public static IEnumerable<(string Description, decimal UnitPrice)> GetCharges(ContainerType containerType)
    {
        var rates = Rates[containerType];
        for (var i = 0; i < ChargeDescriptions.Count; i++)
        {
            yield return (ChargeDescriptions[i], rates[i]);
        }
    }

    public static decimal ComputeSubtotal(int twentyFootCount, int fortyFootCount)
    {
        decimal total = 0;
        if (twentyFootCount > 0)
        {
            total += GetCharges(ContainerType.TwentyFoot).Sum(c => c.UnitPrice) * twentyFootCount;
        }
        if (fortyFootCount > 0)
        {
            total += GetCharges(ContainerType.FortyFoot).Sum(c => c.UnitPrice) * fortyFootCount;
        }
        return total;
    }
}
