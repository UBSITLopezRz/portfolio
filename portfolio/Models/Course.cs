using System.ComponentModel.DataAnnotations;

namespace Portfolio.Models;

// One Course object holds one row of portfolio.course.
public class Course
{
    public long CourseId { get; set; }                   // course_id BIGINT, the primary key

    [Required(ErrorMessage = "Enter the course code.")]
    [RegularExpression(@"^[A-Z]{2,6}[0-9]{1,3}$", ErrorMessage = "Use capital letters then digits, such as DBMWEB1.")]
    public string Code { get; set; } = "";               // code VARCHAR(10) NOT NULL, UNIQUE

    [Required(ErrorMessage = "Enter the course title.")]
    [StringLength(100, ErrorMessage = "The title can be at most 100 characters.")]
    public string Title { get; set; } = "";              // title VARCHAR(100) NOT NULL

    [StringLength(300, ErrorMessage = "The description can be at most 300 characters.")]
    public string? Description { get; set; }             // description VARCHAR(300), may be NULL

    [Range(1, 6, ErrorMessage = "Units must be from 1 to 6.")]
    public int Units { get; set; } = 3;                  // units INTEGER NOT NULL, 1 to 6

    // The text shown in the course dropdown.
    public string Label => Code + " - " + Title;
}