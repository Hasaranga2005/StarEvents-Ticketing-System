using Microsoft.AspNetCore.Mvc;

namespace StarEventsTicketingSystem.Controllers
{
    public class HomeController : Controller
    {
        public IActionResult Index() => View();

        public IActionResult About() => View();

        public IActionResult Privacy() => View();
    }
}
