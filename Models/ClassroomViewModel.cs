using System.ComponentModel.DataAnnotations;

namespace ClassroomManagementSystem.Models;

public class ClassroomViewModel
{
    public int? SessionId { get; set; }

    [Required]
    [StringLength(80)]
    [Display(Name = "Session Name")]
    public string SessionName { get; set; } = "Class A";

    [Range(1, 500, ErrorMessage = "Total students must be between 1 and 500.")]
    [Display(Name = "Total Students")]
    public int TotalStudents { get; set; }

    [Range(1, 50, ErrorMessage = "Rows must be between 1 and 50.")]
    public int Rows { get; set; }

    [Range(1, 50, ErrorMessage = "Columns must be between 1 and 50.")]
    public int Columns { get; set; }

    [Display(Name = "Questions (one per line)")]
    public string? QuestionsInput { get; set; }

    [Display(Name = "Student Names (one per line, optional)")]
    public string? StudentNamesInput { get; set; }

    [Display(Name = "Absent Student Numbers (comma separated, optional)")]
    public string? AbsentStudentsInput { get; set; }

    public int? PickedStudent { get; set; }

    public List<int> RemainingStudents { get; set; } = [];

    public List<int> SelectedStudentsHistory { get; set; } = [];

    public List<string> ShuffledQuestions { get; set; } = [];

    public List<List<int?>> SeatGrid { get; set; } = [];

    public string? RemainingStudentsSerialized { get; set; }

    public string? SelectedStudentsHistorySerialized { get; set; }

    public List<int> AbsentStudents { get; set; } = [];

    public List<string> StudentNames { get; set; } = [];

    public List<StudentPickStat> PickStats { get; set; } = [];

    public List<SavedSessionSummary> RecentSessions { get; set; } = [];
}

public class SavedSessionSummary
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public DateTime UpdatedAt { get; set; }
}

public class StudentPickStat
{
    public int StudentNumber { get; set; }
    public string StudentLabel { get; set; } = string.Empty;
    public int PickCount { get; set; }
}
