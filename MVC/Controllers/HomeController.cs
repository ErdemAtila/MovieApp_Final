using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using MVC.Models;

namespace MVC.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;

        public HomeController(ILogger<HomeController> logger)
        {
            _logger = logger;
        }

        public IActionResult Index()
        {
            return View();
        }

        public ActionResult Index1() // home/index1
        {
            return Content("Hello CTIS!");
        }

        public ActionResult Index2() // home/index2
        {
            return Content("<label style=\"color:red\">Hello CTIS 479!</label>", "text/html");
        }

        public IActionResult Privacy()
        {
            var version = typeof(Program).Assembly.GetName().Version?.ToString() ?? "unknown";
            ViewBag.AppVersion = version;
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
