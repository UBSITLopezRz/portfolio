using System.ComponentModel.DataAnnotations;

namespace Portfolio.Models;

// What the project form sends: the project's columns, plus its images as text, one URL per line.
public class ProjectForm
{
    // The rule for ONE image URL. The controller checks every line of ImageUrls against it.
    public const string ImageUrlPattern = @"^https?://\S+\.(png|jpg|jpeg|gif|webp)$";

    public long ProjectId { get; set; }

    [Required(ErrorMessage = "Choose a course.")]
    [Display(Name = "Course")]
    public long? CourseId { get; set; }

    [Required(ErrorMessage = "Enter the project title.")]
    [StringLength(100, ErrorMessage = "The title can be at most 100 characters.")]
    public string Title { get; set; } = "";

    [StringLength(500, ErrorMessage = "The summary can be at most 500 characters.")]
    public string? Summary { get; set; }

    [StringLength(200, ErrorMessage = "The link can be at most 200 characters.")]
    [RegularExpression(@"^https://(www\.)?(youtube\.com/watch\?v=|youtu\.be/)[A-Za-z0-9_-]{11}$",
        ErrorMessage = "Enter a YouTube link such as https://www.youtube.com/watch?v=XXXXXXXXXXX or https://youtu.be/XXXXXXXXXXX.")]
    [Display(Name = "Video link (YouTube)")]
    public string? VideoUrl { get; set; }

    [Range(1, 5, ErrorMessage = "Difficulty is from 1 to 5.")]
    public int Difficulty { get; set; } = 3;

    [Display(Name = "Completed on")]
    public DateOnly CompletedOn { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    [Display(Name = "Image URLs (one per line)")]
    public string? ImageUrls { get; set; }
}