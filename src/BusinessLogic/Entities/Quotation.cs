using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InterportCargo.BusinessLogic.Entities;

public class Quotation
{
    public int Id { get; set; }

    [Required]
    [Display(Name = "Quotation number")]
    public string QuotationNumber { get; set; } = string.Empty;

    [Display(Name = "Customer")]
    public int CustomerId { get; set; }

    [ForeignKey(nameof(CustomerId))]
    public Customer Customer { get; set; } = null!;

    public int? QuotationRequestId { get; set; }

    [ForeignKey(nameof(QuotationRequestId))]
    public QuotationRequest? QuotationRequest { get; set; }

    [Display(Name = "Date issued")]
    public DateTime DateIssued { get; set; }

    public QuotationStatus Status { get; set; } = QuotationStatus.Draft;

    public string? CustomerResponseMessage { get; set; }

    public DateTime? RespondedAt { get; set; }

    [Display(Name = "20ft containers")]
    public int TwentyFootCount { get; set; }

    [Display(Name = "40ft containers")]
    public int FortyFootCount { get; set; }

    [Display(Name = "Scope")]
    public string Scope { get; set; } = string.Empty;

    [Column(TypeName = "decimal(18,2)")]
    public decimal Subtotal { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    [Display(Name = "Additional charges total")]
    public decimal AdditionalChargesTotal { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    [Display(Name = "Discount total")]
    public decimal DiscountTotal { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    [Display(Name = "GST amount")]
    public decimal GstAmount { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal Total { get; set; }

    public ICollection<QuotationLineItem> LineItems { get; set; } = new List<QuotationLineItem>();

    public ICollection<QuotationAdditionalCharge> AdditionalCharges { get; set; } = new List<QuotationAdditionalCharge>();

    public ICollection<QuotationDiscount> Discounts { get; set; } = new List<QuotationDiscount>();
}
