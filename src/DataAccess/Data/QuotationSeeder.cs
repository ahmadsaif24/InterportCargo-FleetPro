using InterportCargo.BusinessLogic.Entities;
using Microsoft.EntityFrameworkCore;

namespace InterportCargo.DataAccess.Data;

public static class QuotationSeeder
{
    public static async Task SeedDevDataAsync(InterportCargoDbContext db, CancellationToken ct = default)
    {
        if (await db.Quotations.AnyAsync(ct)) return;

        var customers = await EnsureCustomersAsync(db, ct);
        var today = DateTime.Today;

        Quotation Q(string number, int customerIx, int daysAgo, QuotationStatus status) => new()
        {
            QuotationNumber = number,
            CustomerId = customers[customerIx].Id,
            DateIssued = today.AddDays(-daysAgo),
            Status = status
        };

        db.Quotations.AddRange(
            Q("QR098574", 0, 1,  QuotationStatus.Pending),
            Q("QR342981", 1, 3,  QuotationStatus.Accepted),
            Q("QR093148", 2, 7,  QuotationStatus.Rejected),
            Q("QR475103", 3, 10, QuotationStatus.Accepted),
            Q("QR194104", 4, 14, QuotationStatus.Accepted),
            Q("QR526001", 5, 18, QuotationStatus.Pending),
            Q("QR611220", 0, 22, QuotationStatus.Rejected),
            Q("QR700451", 1, 27, QuotationStatus.Accepted),
            Q("QR812377", 2, 33, QuotationStatus.Pending),
            Q("QR918002", 3, 40, QuotationStatus.Accepted),
            Q("QR104488", 4, 48, QuotationStatus.Pending),
            Q("QR210975", 5, 55, QuotationStatus.Rejected));

        await db.SaveChangesAsync(ct);
    }

    private static async Task<List<Customer>> EnsureCustomersAsync(InterportCargoDbContext db, CancellationToken ct)
    {
        var seedDefs = new (string FirstName, string FamilyName, string Email, string Phone, string Company, string Address)[]
        {
            ("Alex", "Sample", "alex@example.com", "0491570001", "Sample Freight 1", "1 Example Lane, Brisbane"),
            ("Blair", "Sample", "blair@example.com", "0491570002", "Sample Freight 2", "2 Example Lane, Brisbane"),
            ("Casey", "Sample", "casey@example.com", "0491570003", "Sample Freight 3", "3 Example Lane, Brisbane"),
            ("Devon", "Sample", "devon@example.com", "0491570004", "Sample Freight 4", "4 Example Lane, Brisbane"),
            ("Eden", "Sample", "eden@example.com", "0491570005", "Sample Freight 5", "5 Example Lane, Brisbane"),
            ("Finley", "Sample", "finley@example.com", "0491570006", "Sample Freight 6", "6 Example Lane, Brisbane"),
        };

        var result = new List<Customer>(seedDefs.Length);

        foreach (var def in seedDefs)
        {
            var existing = await db.Customers.FirstOrDefaultAsync(c => c.Email == def.Email, ct);
            if (existing is not null)
            {
                result.Add(existing);
                continue;
            }

            var c = new Customer
            {
                FirstName = def.FirstName,
                FamilyName = def.FamilyName,
                Email = def.Email,
                PhoneNumber = def.Phone,
                CompanyName = def.Company,
                Address = def.Address,
                PasswordHash = new Microsoft.AspNetCore.Identity.PasswordHasher<Customer>()
                    .HashPassword(new Customer(), Guid.NewGuid().ToString("N"))
            };
            db.Customers.Add(c);
            result.Add(c);
        }

        await db.SaveChangesAsync(ct);
        return result;
    }
}
