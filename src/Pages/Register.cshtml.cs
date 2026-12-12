using InterportCargo.BusinessLogic.Entities;
using InterportCargo.DataAccess.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;

namespace InterportCargo.Pages
{
    public class RegisterModel : PageModel
    {
        private readonly ICustomerRepository _customerRepository;
        private readonly PasswordHasher<Customer> _passwordHasher;

        public RegisterModel(ICustomerRepository customerRepository)
        {
            _customerRepository = customerRepository;
            _passwordHasher = new PasswordHasher<Customer>();
        }

        [BindProperty]
        public Customer Customer { get; set; } = new();

        [BindProperty]
        [Required(ErrorMessage = "Password is required.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [BindProperty]
        [Required(ErrorMessage = "Confirm password is required.")]
        [DataType(DataType.Password)]
        [Compare(nameof(Password), ErrorMessage = "Password and confirm password do not match.")]
        public string ConfirmPassword { get; set; } = string.Empty;

        public void OnGet()
        {
        }

        public IActionResult OnPost()
        {
            ModelState.Remove("Customer.PasswordHash");

            if (!ModelState.IsValid)
            {
                return Page();
            }

            bool emailAlreadyExists = _customerRepository
                .GetAll()
                .Any(c => c.Email.Equals(Customer.Email, StringComparison.OrdinalIgnoreCase));

            if (emailAlreadyExists)
            {
                ModelState.AddModelError("Customer.Email", "A customer with this email already exists.");
                return Page();
            }

            Customer.PasswordHash = _passwordHasher.HashPassword(Customer, Password);

            _customerRepository.Add(Customer);

            TempData["SuccessMessage"] = "Customer account created successfully. Please log in.";

            return RedirectToPage("/CustomerLogin");
        }
    }
}