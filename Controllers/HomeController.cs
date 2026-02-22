using Microsoft.AspNetCore.Mvc;

namespace SecurePoll.Controllers
{
    public class HomeController : Controller
    {
        public IActionResult Index() =>
            User.Identity?.IsAuthenticated == true
                ? RedirectToAction("Dashboard", "Polls")
                : RedirectToAction("Index", "Polls");

        public IActionResult Privacy() => View();

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error() => View();
    }
}
