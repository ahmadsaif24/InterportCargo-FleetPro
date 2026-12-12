using InterportCargo.BusinessLogic.Entities;
using Microsoft.EntityFrameworkCore;

namespace InterportCargo.DataAccess.Data;

public class InterportCargoDbContext : Microsoft.EntityFrameworkCore.DbContext
{
    public InterportCargoDbContext(DbContextOptions<InterportCargoDbContext> options) : base(options)
    {
    }

    public DbSet<Customer> Customers { get; set; }
    public DbSet<Quotation> Quotations { get; set; }
    public DbSet<QuotationLineItem> QuotationLineItems { get; set; }
    public DbSet<QuotationAdditionalCharge> QuotationAdditionalCharges { get; set; }
    public DbSet<QuotationDiscount> QuotationDiscounts { get; set; }
    public DbSet<QuotationRequest> QuotationRequests { get; set; }
}
