using System.Text.Json;
using Portfolio.Data;
using Microsoft.AspNetCore.Mvc;

namespace Portfolio.Controllers;

// VIEWER side (an add-on): a walkable town. Every house is a course. Read-only, same data as the Courses pages.
public class TownController : Controller
{
    private readonly CourseRepository _courses;
    private readonly ProjectRepository _projects;

    public TownController(CourseRepository courses, ProjectRepository projects)
    {
        _courses = courses;
        _projects = projects;
    }

    // GET /Town
    public async Task<IActionResult> Index()
    {
        var courses = await _courses.GetAllAsync();
        var projects = await _projects.GetAllAsync();

        // The game is JavaScript, so the data goes to the page as JSON.
        // (System.Text.Json escapes < and > for us, so a course title cannot break out of the script.)
        var data = new
        {
            owner = "Zaldy Lopez Jr.",
            urls = new
            {
                home = Url.Content("~/"),
                course = Url.Content("~/Courses/Details/"),
                project = Url.Content("~/Projects/Details/"),
                town = Url.Content("~/Town")
            },
            admin = new
            {
                signedIn = User.Identity?.IsAuthenticated == true,
                login = Url.Content("~/Account/Login"),
                logout = Url.Content("~/Account/Logout"),
                editor = Url.Content("~/EditorCourses")
            },
            courses = courses.Select(c => new
            {
                id = c.CourseId,
                code = c.Code,
                title = c.Title,
                description = c.Description ?? "",
                units = c.Units,
                projects = projects.Where(p => p.CourseId == c.CourseId)
                                   .Select(p => new { id = p.ProjectId, title = p.Title, summary = p.Summary ?? "", difficulty = p.Difficulty })
            })
        };
        ViewBag.TownJson = JsonSerializer.Serialize(data);
        return View();
    }
}