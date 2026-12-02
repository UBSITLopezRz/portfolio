using Microsoft.AspNetCore.Authorization;
using System.Text.RegularExpressions;
using Npgsql;
using Portfolio.Data;
using Portfolio.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Portfolio.Controllers;

// EDITOR side: add, edit and delete projects, with their images.
[Authorize]
public class EditorProjectsController : Controller
{
    private readonly ProjectRepository _projects;
    private readonly CourseRepository _courses;
    private readonly ImageRepository _images;

    public EditorProjectsController(ProjectRepository projects, CourseRepository courses, ImageRepository images)
    {
        _projects = projects;
        _courses = courses;
        _images = images;
    }

    // Fills the course dropdown of the form.
    private async Task FillCoursesAsync()
    {
        ViewBag.Courses = new SelectList(await _courses.GetAllAsync(), "CourseId", "Label");
    }

    // Turns the textarea into a list of URLs: one per line, empty lines skipped.
    private static List<string> GetImageUrls(string? text)
    {
        var urls = new List<string>();
        foreach (var line in (text ?? "").Split('\n'))
        {
            var url = line.Trim();
            if (url.Length > 0)
            {
                urls.Add(url);
            }
        }
        return urls;
    }

    // Checks every line of the textarea against the image URL rule, one line at a time.
    // A repeated URL is NOT checked here: the database's UNIQUE rule refuses it, and the transaction rolls back.
    private void CheckImageLines(string? text)
    {
        var lines = (text ?? "").Split('\n');
        for (int i = 0; i < lines.Length; i++)
        {
            var line = lines[i].Trim();
            if (line.Length == 0)
            {
                continue;
            }
            if (line.Length > 500 || !Regex.IsMatch(line, ProjectForm.ImageUrlPattern))
            {
                ModelState.AddModelError("ImageUrls", "Line " + (i + 1) + " is not a valid image URL.");
            }
        }
    }

    // Turns a refusal from the database into a message on the form.
    private void ShowDatabaseMessage(PostgresException ex)
    {
        if (ex.SqlState == PostgresErrorCodes.UniqueViolation && ex.ConstraintName == "uq_image_project_url")
        {
            ModelState.AddModelError("ImageUrls", "The same image URL is listed twice for this project.");
        }
        else if (ex.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            ModelState.AddModelError("Title", "This course already has a project with that title.");
        }
        else if (ex.SqlState == PostgresErrorCodes.CheckViolation)
        {
            ModelState.AddModelError("Difficulty", "The database refused the difficulty: it must be from 1 to 5.");
        }
        else
        {
            ModelState.AddModelError("CourseId", "That course does not exist.");
        }
        ModelState.AddModelError("", "Nothing was saved. The project and its images are saved together, or not at all.");
    }

    // GET /EditorProjects : the list.
    public async Task<IActionResult> Index()
    {
        var projects = await _projects.GetAllAsync();
        return View(projects);
    }

    // GET /EditorProjects/Create : an empty form.
    public async Task<IActionResult> Create()
    {
        await FillCoursesAsync();
        return View(new ProjectForm());
    }

    // POST /EditorProjects/Create : save the project and its images in ONE transaction.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ProjectForm form)
    {
        CheckImageLines(form.ImageUrls);
        if (!ModelState.IsValid)
        {
            await FillCoursesAsync();
            return View(form);
        }
        try
        {
            await _projects.AddWithImagesAsync(form, GetImageUrls(form.ImageUrls));
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation
                                        || ex.SqlState == PostgresErrorCodes.CheckViolation
                                        || ex.SqlState == PostgresErrorCodes.ForeignKeyViolation)
        {
            // The transaction was rolled back: nothing was saved.
            ShowDatabaseMessage(ex);
            await FillCoursesAsync();
            return View(form);
        }
        return RedirectToAction(nameof(Index));
    }

    // GET /EditorProjects/Edit/5 : the form, filled with project 5 and its image URLs.
    public async Task<IActionResult> Edit(long id)
    {
        var project = await _projects.GetByIdAsync(id);
        if (project == null)
        {
            return NotFound();
        }
        var images = await _images.GetByProjectAsync(id);
        var form = new ProjectForm
        {
            ProjectId = project.ProjectId,
            CourseId = project.CourseId,
            Title = project.Title,
            Summary = project.Summary,
            VideoUrl = project.VideoUrl,
            Difficulty = project.Difficulty,
            CompletedOn = project.CompletedOn,
            ImageUrls = string.Join("\n", images.Select(image => image.ImageUrl))
        };
        await FillCoursesAsync();
        return View(form);
    }

    // POST /EditorProjects/Edit : save the project and replace its images in ONE transaction.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(ProjectForm form)
    {
        CheckImageLines(form.ImageUrls);
        if (!ModelState.IsValid)
        {
            await FillCoursesAsync();
            return View(form);
        }
        try
        {
            if (!await _projects.UpdateWithImagesAsync(form, GetImageUrls(form.ImageUrls)))
            {
                return NotFound();
            }
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation
                                        || ex.SqlState == PostgresErrorCodes.CheckViolation
                                        || ex.SqlState == PostgresErrorCodes.ForeignKeyViolation)
        {
            // The transaction was rolled back: the project and its old images are unchanged.
            ShowDatabaseMessage(ex);
            await FillCoursesAsync();
            return View(form);
        }
        return RedirectToAction(nameof(Index));
    }

    // GET /EditorProjects/Delete/5 : ask "are you sure?"
    public async Task<IActionResult> Delete(long id)
    {
        var project = await _projects.GetByIdAsync(id);
        if (project == null)
        {
            return NotFound();
        }
        return View(project);
    }

    // POST /EditorProjects/Delete/5 : the delete was confirmed.
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(long id)
    {
        await _projects.DeleteAsync(id);
        return RedirectToAction(nameof(Index));
    }
}