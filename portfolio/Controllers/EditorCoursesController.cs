using Microsoft.AspNetCore.Authorization;
using Npgsql;
using Portfolio.Data;
using Portfolio.Models;
using Microsoft.AspNetCore.Mvc;

namespace Portfolio.Controllers;

// EDITOR side: add, edit and delete courses.
[Authorize]
public class EditorCoursesController : Controller
{
    private readonly CourseRepository _courses;

    public EditorCoursesController(CourseRepository courses)
    {
        _courses = courses;
    }

    // GET /EditorCourses : the list.
    public async Task<IActionResult> Index()
    {
        var courses = await _courses.GetAllAsync();
        return View(courses);
    }

    // GET /EditorCourses/Create : an empty form.
    public IActionResult Create()
    {
        return View(new Course());
    }

    // POST /EditorCourses/Create : the form was submitted.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Course course)
    {
        if (!ModelState.IsValid)                         // a rule on the form was broken
        {
            return View(course);
        }
        try
        {
            await _courses.AddAsync(course);
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            // Another course already uses this code.
            ModelState.AddModelError("Code", "Another course already uses this code.");
            return View(course);
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.CheckViolation)
        {
            // The database refused a value that breaks a CHECK rule (units from 1 to 6).
            ModelState.AddModelError("Units", "The database refused the units: they must be from 1 to 6.");
            return View(course);
        }
        return RedirectToAction(nameof(Index));
    }

    // GET /EditorCourses/Edit/5 : the form, filled with course 5.
    public async Task<IActionResult> Edit(long id)
    {
        var course = await _courses.GetByIdAsync(id);
        if (course == null)
        {
            return NotFound();
        }
        return View(course);
    }

    // POST /EditorCourses/Edit : the changed form was submitted.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Course course)
    {
        if (!ModelState.IsValid)
        {
            return View(course);
        }
        try
        {
            await _courses.UpdateAsync(course);
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            ModelState.AddModelError("Code", "Another course already uses this code.");
            return View(course);
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.CheckViolation)
        {
            ModelState.AddModelError("Units", "The database refused the units: they must be from 1 to 6.");
            return View(course);
        }
        return RedirectToAction(nameof(Index));
    }

    // GET /EditorCourses/Delete/5 : ask "are you sure?"
    public async Task<IActionResult> Delete(long id)
    {
        var course = await _courses.GetByIdAsync(id);
        if (course == null)
        {
            return NotFound();
        }
        return View(course);
    }

    // POST /EditorCourses/Delete/5 : the delete was confirmed.
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(long id)
    {
        try
        {
            await _courses.DeleteAsync(id);
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.ForeignKeyViolation)
        {
            // The course still has projects: show the Delete page again with a message.
            var course = await _courses.GetByIdAsync(id);
            if (course == null)
            {
                return NotFound();
            }
            ViewBag.Error = "This course still has projects, so the database will not delete it.";
            return View("Delete", course);
        }
        return RedirectToAction(nameof(Index));
    }
}