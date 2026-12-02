namespace Portfolio.Models;

// One Project object holds one row of portfolio.project, joined with its course.
// The viewer pages use it. The editor form uses ProjectForm.
public class Project
{
    public long ProjectId { get; set; }
    public long CourseId { get; set; }
    public string Title { get; set; } = "";
    public string? Summary { get; set; }                 // may be NULL
    public string? VideoUrl { get; set; }                // may be NULL
    public int Difficulty { get; set; }
    public DateOnly CompletedOn { get; set; }

    public string CourseCode { get; set; } = "";         // from the joined course row
    public string CourseTitle { get; set; } = "";
    public string? CoverUrl { get; set; }                // the first image, or null when there is none

    public List<ProjectImage> Images { get; set; } = new();
}