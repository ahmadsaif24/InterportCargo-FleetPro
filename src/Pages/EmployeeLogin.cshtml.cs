using InterportCargo.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;

namespace InterportCargo.Pages
{
    public class EmployeeLoginModel : PageModel
    {
        private readonly IEmployeeIdentityService _identityService;
        private readonly ILogger<EmployeeLoginModel> _logger;

        public EmployeeLoginModel(
            IEmployeeIdentityService identityService,
            ILogger<EmployeeLoginModel> logger)
        {
            _identityService = identityService;
            _logger = logger;
        }

        [BindProperty]
        [Required(ErrorMessage = "Employee email is required.")]
        [EmailAddress(ErrorMessage = "Enter a valid employee email address.")]
        public string StaffEmail { get; set; } = string.Empty;

        [BindProperty]
        [Required(ErrorMessage = "Unique HR key is required.")]
        public string HRKey { get; set; } = string.Empty;

        public void OnGet()
        {
        }

        public async Task<IActionResult> OnPostAsync(CancellationToken ct)
        {
            if (!ModelState.IsValid)
            {
                return Page();
            }

            try
            {
                var result = await _identityService.Authenticate(StaffEmail, HRKey, ct);

                if (!result.Success || result.Employee is null)
                {
                    ModelState.AddModelError(string.Empty, "Invalid employee email or HR key.");
                    return Page();
                }

                var staff = result.Employee;
                HttpContext.Session.SetInt32("StaffId", staff.Id);
                HttpContext.Session.SetString("StaffFirstName", staff.FirstName);
                HttpContext.Session.SetString("StaffLastName", staff.LastName);
                HttpContext.Session.SetString("UserRole", staff.JobTitle);

                return RedirectToPage("/Index");
            }
            catch (UnauthorizedAccessException)
            {
                ModelState.AddModelError(string.Empty, "Invalid employee email or HR key.");
                return Page();
            }
            catch (Exception ex) when (ex is HttpRequestException or InvalidOperationException or TaskCanceledException)
            {
                _logger.LogError(ex, "HR identity service failed for {Email}", StaffEmail);
                ModelState.AddModelError(string.Empty, "HR system is currently unavailable. Please try again shortly.");
                return Page();
            }
        }
    }
}
