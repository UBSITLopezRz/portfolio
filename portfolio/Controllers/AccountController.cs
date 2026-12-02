using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;

namespace Portfolio.Controllers;

// Signing in and out of the editor side.
public class AccountController : Controller
{
    private readonly IConfiguration _config;

    public AccountController(IConfiguration config)
    {
        _config = config;
    }

    // GET /Account/Login : the sign-in form.
    public IActionResult Login(string? returnUrl)
    {
        ViewBag.ReturnUrl = returnUrl;
        return View();
    }

    // POST /Account/Login : the form was submitted. The right password comes from User Secrets.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(string? password, string? returnUrl, string? failUrl)
    {
        var expected = _config["EditorPassword"];
        if (string.IsNullOrEmpty(expected) || password != expected)
        {
            // Came from the Admin house in the Town? Go back there with a message.
            if (!string.IsNullOrEmpty(failUrl) && Url.IsLocalUrl(failUrl))
            {
                return LocalRedirect(failUrl);
            }
            ViewBag.Error = "That password is not correct.";
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        var identity = new ClaimsIdentity(new[] { new Claim(ClaimTypes.Name, "editor") }, "PortfolioCookie");
        await HttpContext.SignInAsync("PortfolioCookie", new ClaimsPrincipal(identity));

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return LocalRedirect(returnUrl);
        }
        return RedirectToAction("Index", "EditorCourses");
    }

    // POST /Account/Logout
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync("PortfolioCookie");
        return RedirectToAction("Index", "Town");
    }
}