using Portfolio.Data;
using Microsoft.AspNetCore.Mvc;

namespace Portfolio.Controllers;

// VIEWER side: one project with its images and video. Read-only.
public class ProjectsController : Controller
{
    private readonly ProjectRepository _projects;
    private readonly ImageRepository _images;

    public ProjectsController(ProjectRepository projects, ImageRepository images)
    {
        _projects = projects;
        _images = images;
    }

    // GET /Projects/Details/5
    public async Task<IActionResult> Details(long id)
    {
        var project = await _projects.GetByIdAsync(id);
        if (project == null)
        {
            return NotFound();
        }
        project.Images = await _images.GetByProjectAsync(id);
        return View(project);
    }
}