using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Portfolio.Controllers;

public class HomeController : Controller
{
    private readonly ILogger<HomeController> _logger;

    public HomeController(ILogger<HomeController> logger)
    {
        _logger = logger;
    }

    // GET / : the welcome page.
    public IActionResult Index()
    {
        return View();
    }

    // GET /Home/Error : the friendly page for anything unexpected (set up in Program.cs).
    public IActionResult Error()
    {
        // Write the real exception to the Output window, so we can see what went wrong.
        var feature = HttpContext.Features.Get<IExceptionHandlerFeature>();
        if (feature != null)
        {
            _logger.LogError(feature.Error, "Unexpected error at {Path}", feature.Path);
        }
        return View();
    }

    // GET /Home/StatusPage?code=404 : the friendly page for a status such as 404 (set up in Program.cs).
    public IActionResult StatusPage(int code)
    {
        ViewBag.Code = code;
        return View();
    }
}