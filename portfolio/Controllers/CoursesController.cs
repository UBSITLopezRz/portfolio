using Portfolio.Data;
using Microsoft.AspNetCore.Mvc;

namespace Portfolio.Controllers;

// VIEWER side: the courses and their projects. Read-only.
public class CoursesController : Controller
{
    private readonly CourseRepository _courses;
    private readonly ProjectRepository _projects;

    // ASP.NET Core hands in the repositories, because Program.cs registered them.
    public CoursesController(CourseRepository courses, ProjectRepository projects)
    {
        _courses = courses;
        _projects = projects;
    }

    // GET /Courses : every course.
    public async Task<IActionResult> Index()
    {
        var courses = await _courses.GetAllAsync();
        return View(courses);
    }

    // GET /Courses/Details/5 : one course and its projects.
    public async Task<IActionResult> Details(long id)
    {
        var course = await _courses.GetByIdAsync(id);
        if (course == null)
        {
            return NotFound();
        }
        ViewBag.Projects = await _projects.GetByCourseAsync(id);
        return View(course);
    }
}