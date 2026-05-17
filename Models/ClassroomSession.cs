namespace ClassroomManagementSystem.Models;

public class ClassroomSession
{
    public int Id { get; set; }
    public string SessionName { get; set; } = string.Empty;
    public int TotalStudents { get; set; }
    public int Rows { get; set; }
    public int Columns { get; set; }
    public string QuestionsInput { get; set; } = string.Empty;
    public string RemainingStudentsSerialized { get; set; } = string.Empty;
    public string SelectedStudentsHistorySerialized { get; set; } = string.Empty;
    public string ShuffledQuestionsSerialized { get; set; } = string.Empty;
    public int? PickedStudent { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
