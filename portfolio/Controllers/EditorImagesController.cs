using Microsoft.AspNetCore.Authorization;
using Npgsql;
using Portfolio.Data;
using Portfolio.Models;
using Microsoft.AspNetCore.Mvc;

namespace Portfolio.Controllers;

// EDITOR side: add, edit and delete the images of one project, one at a time.
[Authorize]
public class EditorImagesController : Controller
{
    private readonly ImageRepository _images;
    private readonly ProjectRepository _projects;

    public EditorImagesController(ImageRepository images, ProjectRepository projects)
    {
        _images = images;
        _projects = projects;
    }

    // GET /EditorImages?projectId=5 : the images of project 5.
    public async Task<IActionResult> Index(long projectId)
    {
        var project = await _projects.GetByIdAsync(projectId);
        if (project == null)
        {
            return NotFound();
        }
        project.Images = await _images.GetByProjectAsync(projectId);
        return View(project);
    }

    // GET /EditorImages/Create?projectId=5 : an empty form for project 5.
    public async Task<IActionResult> Create(long projectId)
    {
        if (await _projects.GetByIdAsync(projectId) == null)
        {
            return NotFound();
        }
        return View(new ProjectImage { ProjectId = projectId });
    }

    // POST /EditorImages/Create : the form was submitted.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ProjectImage image)
    {
        if (!ModelState.IsValid)
        {
            return View(image);
        }
        try
        {
            await _images.AddAsync(image);
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            ModelState.AddModelError("ImageUrl", "This project already has that image.");
            return View(image);
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.ForeignKeyViolation)
        {
            return NotFound();                           // the project does not exist
        }
        return RedirectToAction(nameof(Index), new { projectId = image.ProjectId });
    }

    // GET /EditorImages/Edit/7 : the form, filled with image 7.
    public async Task<IActionResult> Edit(long id)
    {
        var image = await _images.GetByIdAsync(id);
        if (image == null)
        {
            return NotFound();
        }
        return View(image);
    }

    // POST /EditorImages/Edit : the changed form was submitted.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(ProjectImage image)
    {
        if (!ModelState.IsValid)
        {
            return View(image);
        }
        try
        {
            await _images.UpdateAsync(image);
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            ModelState.AddModelError("ImageUrl", "This project already has that image.");
            return View(image);
        }
        return RedirectToAction(nameof(Index), new { projectId = image.ProjectId });
    }

    // GET /EditorImages/Delete/7 : ask "are you sure?"
    public async Task<IActionResult> Delete(long id)
    {
        var image = await _images.GetByIdAsync(id);
        if (image == null)
        {
            return NotFound();
        }
        return View(image);
    }

    // POST /EditorImages/Delete/7 : the delete was confirmed.
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(long id)
    {
        var image = await _images.GetByIdAsync(id);
        if (image == null)
        {
            return NotFound();
        }
        await _images.DeleteAsync(id);
        return RedirectToAction(nameof(Index), new { projectId = image.ProjectId });
    }
}