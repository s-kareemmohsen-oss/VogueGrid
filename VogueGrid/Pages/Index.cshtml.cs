using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace VogueGrid.Pages
{
    public class IndexModel : PageModel
    {
        [BindProperty(SupportsGet = true)]
        public bool ShowRegister { get; set; } = false;

        // Login inputs
        [BindProperty] public string LoginEmail { get; set; } = string.Empty;
        [BindProperty] public string LoginPassword { get; set; } = string.Empty;

        // Register inputs
        [BindProperty] public string FirstName { get; set; } = string.Empty;
        [BindProperty] public string LastName { get; set; } = string.Empty;
        [BindProperty] public string Username { get; set; } = string.Empty;
        [BindProperty] public string Email { get; set; } = string.Empty;
        [BindProperty] public string PhoneNumber { get; set; } = string.Empty;
        [BindProperty] public string Password { get; set; } = string.Empty;
        [BindProperty] public string PreferredSize { get; set; } = "M";
        [BindProperty] public string AddressCity { get; set; } = string.Empty;
        [BindProperty] public string AddressStreet { get; set; } = string.Empty;
        [BindProperty] public string BuildingNo { get; set; } = string.Empty;

        public string? ErrorMessage { get; set; }

        public void OnGet() { }

        public IActionResult OnPostLogin()
        {
            string email = LoginEmail.Trim().ToLower();

            if (email.StartsWith("a-"))
            {
                HttpContext.Session.SetString("UserRole", "Admin");
                HttpContext.Session.SetString("UserName", email);
                return RedirectToPage("/Admin/Dashboard"); 
            }
            else if (email.StartsWith("s-"))
            {
                HttpContext.Session.SetString("UserRole", "Associate");
                HttpContext.Session.SetString("UserName", email);
                return RedirectToPage("/Associate/OrdersPOS");
            }
            else if (email.StartsWith("c-"))
            {
                HttpContext.Session.SetString("UserRole", "Customer");
                HttpContext.Session.SetString("UserName", email);
                return RedirectToPage("/Customer/Catalog"); 
            }
            else
            {
                ErrorMessage = "Invalid email prefix. Use c- (Customer), s- (Sales Associate), or a- (Admin).";
                return Page();
            }
        }

        public IActionResult OnPostRegister()
        {
            HttpContext.Session.SetString("UserRole", "Customer");
            HttpContext.Session.SetString("UserName", Email.Trim().ToLower());
            return RedirectToPage("/Customer/Catalog");
        }

        public IActionResult OnGetLogout()
        {
            HttpContext.Session.Clear();
            return RedirectToPage("/Index");
        }
    }
}

