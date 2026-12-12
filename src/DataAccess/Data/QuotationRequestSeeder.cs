using InterportCargo.BusinessLogic.Entities;
using Microsoft.EntityFrameworkCore;

namespace InterportCargo.DataAccess.Data;

public static class QuotationRequestSeeder
{
    public static async Task SeedDevDataAsync(
        InterportCargoDbContext db,
        CancellationToken ct = default)
    {
        var customers = await db.Customers
            .OrderBy(c => c.Id)
            .ToListAsync(ct);

        if (!customers.Any())
        {
            return;
        }

        foreach (var customer in customers)
        {
            var alreadySeededForCustomer = await db.QuotationRequests
                .AnyAsync(q => q.CustomerId == customer.Id, ct);

            if (alreadySeededForCustomer)
            {
                continue;
            }

            var customerName = $"{customer.FirstName} {customer.FamilyName}".Trim();

            QuotationRequest CreateRequest(
                string requestId,
                int daysAgo,
                QuotationRequestStatus status,
                string source,
                string destination,
                int numberOfContainers,
                string packageNature,
                bool isImport,
                bool isExport,
                bool requiresPacking,
                bool requiresUnpacking,
                bool requiresQuarantine,
                bool requiresFumigation,
                string? specialRequirements)
            {
                return new QuotationRequest
                {
                    RequestID = requestId,
                    CustomerId = customer.Id,

                    SourceLocation = source,
                    DestinationLocation = destination,
                    NumberOfContainers = numberOfContainers,
                    PackageNature = packageNature,

                    IsImport = isImport,
                    IsExport = isExport,
                    RequiresPacking = requiresPacking,
                    RequiresUnpacking = requiresUnpacking,
                    RequiresQuarantine = requiresQuarantine,
                    RequiresFumigation = requiresFumigation,

                    SpecialRequirements = specialRequirements,
                    Status = status,
                    CreatedAt = DateTime.Today.AddDays(-daysAgo)
                };
            }

            var requestPrefix = $"QR{customer.Id}";

            db.QuotationRequests.AddRange(
                CreateRequest(
                    requestId: $"{requestPrefix}01",
                    daysAgo: 1,
                    status: QuotationRequestStatus.PendingApproval,
                    source: "Brisbane, QLD",
                    destination: "Port of Brisbane",
                    numberOfContainers: 3,
                    packageNature: "Heavy freight",
                    isImport: false,
                    isExport: true,
                    requiresPacking: true,
                    requiresUnpacking: false,
                    requiresQuarantine: false,
                    requiresFumigation: false,
                    specialRequirements: "Fragile item"),

                CreateRequest(
                    requestId: $"{requestPrefix}02",
                    daysAgo: 3,
                    status: QuotationRequestStatus.Rejected,
                    source: "Brisbane, QLD",
                    destination: "Sydney, NSW",
                    numberOfContainers: 2,
                    packageNature: "General cargo",
                    isImport: true,
                    isExport: false,
                    requiresPacking: false,
                    requiresUnpacking: true,
                    requiresQuarantine: true,
                    requiresFumigation: false,
                    specialRequirements: "Requires quarantine inspection"),

                CreateRequest(
                    requestId: $"{requestPrefix}03",
                    daysAgo: 7,
                    status: QuotationRequestStatus.Accepted,
                    source: "Melbourne, VIC",
                    destination: "Brisbane, QLD",
                    numberOfContainers: 1,
                    packageNature: "Storage goods",
                    isImport: false,
                    isExport: false,
                    requiresPacking: true,
                    requiresUnpacking: false,
                    requiresQuarantine: false,
                    requiresFumigation: true,
                    specialRequirements: "Storage and fumigation required before release")
            );
        }

        await db.SaveChangesAsync(ct);
    }
}