using System.Diagnostics;
using System.Text.Json;
using ClassroomManagementSystem.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ClassroomManagementSystem.Models;

namespace ClassroomManagementSystem.Controllers;

public class HomeController(AppDbContext dbContext) : Controller
{
    private static readonly Random RandomGenerator = new();

    public async Task<IActionResult> Index()
    {
        var model = new ClassroomViewModel
        {
            TotalStudents = 30,
            Rows = 5,
            Columns = 6
        };

        HydrateDisplayData(model);
        await PopulateRecentSessionsAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> GenerateArrangement(ClassroomViewModel model)
    {
        if (!ModelState.IsValid)
        {
            model = BuildGridAndSerializedState(model);
            await PopulateRecentSessionsAsync(model);
            return View("Index", model);
        }

        if (model.Rows * model.Columns < model.TotalStudents)
        {
            ModelState.AddModelError(string.Empty, "Rows x Columns must be enough to seat all students.");
            model = BuildGridAndSerializedState(model);
            HydrateDisplayData(model);
            await PopulateRecentSessionsAsync(model);
            return View("Index", model);
        }

        HydrateDisplayData(model);
        model.PickedStudent = null;
        model.RemainingStudents = Enumerable.Range(1, model.TotalStudents)
            .Where(studentNumber => !model.AbsentStudents.Contains(studentNumber))
            .ToList();
        model.SelectedStudentsHistory = [];
        model.ShuffledQuestions = [];

        if (model.RemainingStudents.Count == 0)
        {
            ModelState.AddModelError(string.Empty, "All students are marked absent. Please update absent list.");
            model = BuildGridAndSerializedState(model);
            HydrateDisplayData(model);
            await PopulateRecentSessionsAsync(model);
            return View("Index", model);
        }

        await SaveSessionAsync(model);
        model = BuildGridAndSerializedState(model);
        HydrateDisplayData(model);
        await PopulateRecentSessionsAsync(model);
        return View("Index", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PickRandomStudent(ClassroomViewModel model)
    {
        RestoreState(model);
        HydrateDisplayData(model);

        if (model.TotalStudents <= 0)
        {
            ModelState.AddModelError(string.Empty, "Generate seating first.");
            model = BuildGridAndSerializedState(model);
            await PopulateRecentSessionsAsync(model);
            return View("Index", model);
        }

        if (model.RemainingStudents.Count == 0)
        {
            model.PickedStudent = null;
            ModelState.AddModelError(string.Empty, "All students have been picked. Use reset to start again.");
            model = BuildGridAndSerializedState(model);
            await PopulateRecentSessionsAsync(model);
            return View("Index", model);
        }

        var pickedIndex = RandomGenerator.Next(model.RemainingStudents.Count);
        var pickedStudent = model.RemainingStudents[pickedIndex];

        model.RemainingStudents.RemoveAt(pickedIndex);
        model.SelectedStudentsHistory.Add(pickedStudent);
        model.PickedStudent = pickedStudent;
        await SaveSessionAsync(model);
        model = BuildGridAndSerializedState(model);
        HydrateDisplayData(model);
        await PopulateRecentSessionsAsync(model);

        return View("Index", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ShuffleQuestions(ClassroomViewModel model)
    {
        RestoreState(model);
        HydrateDisplayData(model);

        var questions = (model.QuestionsInput ?? string.Empty)
            .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries)
            .Select(q => q.Trim())
            .Where(q => !string.IsNullOrWhiteSpace(q))
            .ToList();

        for (var i = questions.Count - 1; i > 0; i--)
        {
            var swapIndex = RandomGenerator.Next(i + 1);
            (questions[i], questions[swapIndex]) = (questions[swapIndex], questions[i]);
        }

        model.ShuffledQuestions = questions;
        await SaveSessionAsync(model);
        model = BuildGridAndSerializedState(model);
        HydrateDisplayData(model);
        await PopulateRecentSessionsAsync(model);
        return View("Index", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UndoLastPick(ClassroomViewModel model)
    {
        RestoreState(model);
        HydrateDisplayData(model);

        if (model.SelectedStudentsHistory.Count == 0)
        {
            ModelState.AddModelError(string.Empty, "No picked student to undo.");
            model = BuildGridAndSerializedState(model);
            await PopulateRecentSessionsAsync(model);
            return View("Index", model);
        }

        var lastPicked = model.SelectedStudentsHistory[^1];
        model.SelectedStudentsHistory.RemoveAt(model.SelectedStudentsHistory.Count - 1);
        model.PickedStudent = model.SelectedStudentsHistory.Count > 0
            ? model.SelectedStudentsHistory[^1]
            : null;

        if (!model.RemainingStudents.Contains(lastPicked) && !model.AbsentStudents.Contains(lastPicked))
        {
            model.RemainingStudents.Add(lastPicked);
            model.RemainingStudents = model.RemainingStudents.OrderBy(x => x).ToList();
        }

        await SaveSessionAsync(model);
        model = BuildGridAndSerializedState(model);
        HydrateDisplayData(model);
        await PopulateRecentSessionsAsync(model);
        return View("Index", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reset(ClassroomViewModel model)
    {
        if (model.SessionId is > 0)
        {
            var session = await dbContext.ClassroomSessions.FirstOrDefaultAsync(x => x.Id == model.SessionId.Value);
            if (session is not null)
            {
                session.RemainingStudentsSerialized = string.Join(",", Enumerable.Range(1, session.TotalStudents));
                session.SelectedStudentsHistorySerialized = string.Empty;
                session.ShuffledQuestionsSerialized = string.Empty;
                session.PickedStudent = null;
                session.UpdatedAt = DateTime.UtcNow;
                await dbContext.SaveChangesAsync();
            }
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> LoadSession(int sessionId)
    {
        var session = await dbContext.ClassroomSessions.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == sessionId);

        if (session is null)
        {
            return RedirectToAction(nameof(Index));
        }

        var model = new ClassroomViewModel
        {
            SessionId = session.Id,
            SessionName = session.SessionName,
            TotalStudents = session.TotalStudents,
            Rows = session.Rows,
            Columns = session.Columns,
            QuestionsInput = session.QuestionsInput,
            RemainingStudentsSerialized = session.RemainingStudentsSerialized,
            SelectedStudentsHistorySerialized = session.SelectedStudentsHistorySerialized,
            PickedStudent = session.PickedStudent,
            ShuffledQuestions = DeserializeQuestions(session.ShuffledQuestionsSerialized)
        };

        RestoreState(model);
        model = BuildGridAndSerializedState(model);
        HydrateDisplayData(model);
        await PopulateRecentSessionsAsync(model);
        return View("Index", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteSession(int sessionId)
    {
        var session = await dbContext.ClassroomSessions.FirstOrDefaultAsync(x => x.Id == sessionId);
        if (session is not null)
        {
            dbContext.ClassroomSessions.Remove(session);
            await dbContext.SaveChangesAsync();
        }

        return RedirectToAction(nameof(Index));
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }

    private async Task SaveSessionAsync(ClassroomViewModel model)
    {
        var serializedShuffled = SerializeQuestions(model.ShuffledQuestions);
        var now = DateTime.UtcNow;
        ClassroomSession? session = null;

        if (model.SessionId is > 0)
        {
            session = await dbContext.ClassroomSessions.FirstOrDefaultAsync(x => x.Id == model.SessionId.Value);
        }

        if (session is null)
        {
            session = new ClassroomSession
            {
                CreatedAt = now
            };
            dbContext.ClassroomSessions.Add(session);
        }

        session.SessionName = model.SessionName.Trim();
        session.TotalStudents = model.TotalStudents;
        session.Rows = model.Rows;
        session.Columns = model.Columns;
        session.QuestionsInput = model.QuestionsInput ?? string.Empty;
        session.RemainingStudentsSerialized = string.Join(",", model.RemainingStudents);
        session.SelectedStudentsHistorySerialized = string.Join(",", model.SelectedStudentsHistory);
        session.ShuffledQuestionsSerialized = serializedShuffled;
        session.PickedStudent = model.PickedStudent;
        session.UpdatedAt = now;

        await dbContext.SaveChangesAsync();
        model.SessionId = session.Id;
    }

    private async Task PopulateRecentSessionsAsync(ClassroomViewModel model)
    {
        model.RecentSessions = await dbContext.ClassroomSessions.AsNoTracking()
            .OrderByDescending(x => x.UpdatedAt)
            .Take(8)
            .Select(x => new SavedSessionSummary
            {
                Id = x.Id,
                Name = x.SessionName,
                UpdatedAt = x.UpdatedAt
            })
            .ToListAsync();
    }

    private static ClassroomViewModel BuildGridAndSerializedState(ClassroomViewModel model)
    {
        model.SeatGrid = [];

        var seatNumber = 1;
        for (var row = 0; row < model.Rows; row++)
        {
            var seatRow = new List<int?>();

            for (var col = 0; col < model.Columns; col++)
            {
                if (seatNumber <= model.TotalStudents)
                {
                    seatRow.Add(seatNumber);
                    seatNumber++;
                }
                else
                {
                    seatRow.Add(null);
                }
            }

            model.SeatGrid.Add(seatRow);
        }

        model.RemainingStudentsSerialized = string.Join(",", model.RemainingStudents);
        model.SelectedStudentsHistorySerialized = string.Join(",", model.SelectedStudentsHistory);

        return model;
    }

    private static void HydrateDisplayData(ClassroomViewModel model)
    {
        model.StudentNames = ParseStudentNames(model.StudentNamesInput, model.TotalStudents);
        model.AbsentStudents = ParseNumberList(model.AbsentStudentsInput)
            .Where(number => number <= model.TotalStudents)
            .Distinct()
            .OrderBy(number => number)
            .ToList();

        model.PickStats = model.SelectedStudentsHistory
            .GroupBy(x => x)
            .OrderByDescending(g => g.Count())
            .ThenBy(g => g.Key)
            .Select(g => new StudentPickStat
            {
                StudentNumber = g.Key,
                StudentLabel = GetStudentLabel(g.Key, model.StudentNames),
                PickCount = g.Count()
            })
            .ToList();
    }

    private static void RestoreState(ClassroomViewModel model)
    {
        model.RemainingStudents = ParseNumberList(model.RemainingStudentsSerialized);
        model.SelectedStudentsHistory = ParseNumberList(model.SelectedStudentsHistorySerialized);
    }

    private static List<int> ParseNumberList(string? serializedData)
    {
        if (string.IsNullOrWhiteSpace(serializedData))
        {
            return [];
        }

        return serializedData
            .Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(value => int.TryParse(value, out var number) ? number : 0)
            .Where(number => number > 0)
            .ToList();
    }

    private static List<string> ParseStudentNames(string? input, int totalStudents)
    {
        var providedNames = (input ?? string.Empty)
            .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries)
            .Select(name => name.Trim())
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .ToList();

        var names = new List<string>(totalStudents);
        for (var i = 1; i <= totalStudents; i++)
        {
            names.Add(i <= providedNames.Count ? providedNames[i - 1] : $"Student {i}");
        }

        return names;
    }

    private static string GetStudentLabel(int studentNumber, List<string> names)
    {
        if (studentNumber <= 0 || studentNumber > names.Count)
        {
            return $"Student {studentNumber}";
        }

        return $"{studentNumber} - {names[studentNumber - 1]}";
    }

    private static string SerializeQuestions(List<string> questions)
    {
        return JsonSerializer.Serialize(questions ?? []);
    }

    private static List<string> DeserializeQuestions(string? serializedData)
    {
        if (string.IsNullOrWhiteSpace(serializedData))
        {
            return [];
        }

        return JsonSerializer.Deserialize<List<string>>(serializedData) ?? [];
    }
}
