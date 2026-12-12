using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace InterportCargo.Pages;

public class IndexModel : PageModel
{
    private readonly ILogger<IndexModel> _logger;

    public IndexModel(ILogger<IndexModel> logger)
    {
        _logger = logger;
    }

    public IActionResult OnGet()
    {
        var userRole = HttpContext.Session.GetString("UserRole");

        if (userRole == "Customer")
        {
            return RedirectToPage("/CustomerDashboard");
        }

        if (userRole == null)
        {
            return Page();
        }

        return RedirectToPage("/StaffDashboard");
    }
}
