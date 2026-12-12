using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InterportCargo.BusinessLogic.Entities;

public class QuotationRequest
{
    public int Id { get; set; }

    [Required]
    public string RequestID { get; set; } = string.Empty;

    [Required]
    [Display(Name = "Customer")]
    public int CustomerId { get; set; }

    [ForeignKey(nameof(CustomerId))]
    public Customer Customer { get; set; } = null!;

    [Required]
    public string SourceLocation { get; set; } = string.Empty;

    [Required]
    public string DestinationLocation { get; set; } = string.Empty;

    [Required]
    [Range(1, 100, ErrorMessage = "Number of containers must be at least 1.")]
    public int NumberOfContainers { get; set; }

    [Required]
    public string PackageNature { get; set; } = string.Empty;

    public bool IsImport { get; set; }

    public bool IsExport { get; set; }

    public bool RequiresPacking { get; set; }

    public bool RequiresUnpacking { get; set; }

    public bool RequiresQuarantine { get; set; }

    public bool RequiresFumigation { get; set; }

    public string? SpecialRequirements { get; set; }

    [Required]
    public QuotationRequestStatus Status { get; set; } = QuotationRequestStatus.PendingApproval;

    public string? RejectionMessage { get; set; }

    public string? ReviewedByStaffName { get; set; }

    public DateTime? ReviewedAt { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
