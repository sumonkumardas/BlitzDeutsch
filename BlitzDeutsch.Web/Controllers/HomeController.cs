using Microsoft.AspNetCore.Mvc;

namespace BlitzDeutsch.Web.Controllers;

public class HomeController : Controller
{
    // Redirect landing page to login
    public IActionResult Index()
    {
        return RedirectToAction("Login", "Account");
    }
}
