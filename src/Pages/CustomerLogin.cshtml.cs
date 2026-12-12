using InterportCargo.BusinessLogic.Entities;
using InterportCargo.DataAccess.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;

namespace InterportCargo.Pages
{
    public class CustomerLoginModel : PageModel
    {
        private readonly ICustomerRepository _customerRepository;
        private readonly PasswordHasher<Customer> _passwordHasher;

        public CustomerLoginModel(ICustomerRepository customerRepository)
        {
            _customerRepository = customerRepository;
            _passwordHasher = new PasswordHasher<Customer>();
        }

        [BindProperty]
        [Required(ErrorMessage = "Username / email address is required.")]
        [EmailAddress(ErrorMessage = "Enter a valid email address.")]
        public string Username { get; set; } = string.Empty;

        [BindProperty]
        [Required(ErrorMessage = "Password is required.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        public IActionResult OnGet()
        {
            var userRole = HttpContext.Session.GetString("UserRole");

            if (userRole == "Customer")
            {
                return RedirectToPage("/CustomerDashboard");
            }
            return Page();
        }

        public IActionResult OnPost()
        {
            if (!ModelState.IsValid)
            {
                return Page();
            }

            var customer = _customerRepository
                .GetAll()
                .FirstOrDefault(c => c.Email.Equals(Username, StringComparison.OrdinalIgnoreCase));

            if (customer == null)
            {
                ModelState.AddModelError(string.Empty, "Invalid username or password.");
                return Page();
            }

            var passwordResult = _passwordHasher.VerifyHashedPassword(
                customer,
                customer.PasswordHash,
                Password
            );

            if (passwordResult == PasswordVerificationResult.Failed)
            {
                ModelState.AddModelError(string.Empty, "Invalid username or password.");
                return Page();
            }

            HttpContext.Session.SetInt32("CustomerId", customer.Id);
            HttpContext.Session.SetString("CustomerName", $"{customer.FirstName} {customer.FamilyName}");
            HttpContext.Session.SetString("UserRole", "Customer");

            return RedirectToPage("/CustomerDashboard");
        }
    }
}