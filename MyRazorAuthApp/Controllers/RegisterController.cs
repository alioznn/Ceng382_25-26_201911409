using Microsoft.AspNetCore.Mvc;

namespace MyRazorAuthApp.Controllers
{
    public class RegisterController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}