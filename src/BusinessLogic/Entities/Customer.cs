using System.ComponentModel.DataAnnotations;

namespace InterportCargo.BusinessLogic.Entities;

public class Customer
{
    public int Id { get; set; }

    [Required(ErrorMessage = "First name is required.")]
    [Display(Name = "First name")]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Family name is required.")]
    [Display(Name = "Family name")]
    public string FamilyName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email address is required.")]
    [EmailAddress(ErrorMessage = "Enter a valid email address.")]
    [Display(Name = "Email address")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Phone number is required.")]
    [Phone(ErrorMessage = "Enter a valid phone number.")]
    [Display(Name = "Phone number")]
    public string PhoneNumber { get; set; } = string.Empty;

    [Display(Name = "Company name")]
    public string? CompanyName { get; set; }

    [Required(ErrorMessage = "Company address is required.")]
    [Display(Name = "Company address")]
    public string Address { get; set; } = string.Empty;

    [Required]
    public string PasswordHash { get; set; } = string.Empty;
}
