using ClassroomManagementSystem.Models;
using Microsoft.EntityFrameworkCore;

namespace ClassroomManagementSystem.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<ClassroomSession> ClassroomSessions => Set<ClassroomSession>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ClassroomSession>()
            .Property(x => x.SessionName)
            .HasMaxLength(80);

        modelBuilder.Entity<ClassroomSession>()
            .Property(x => x.QuestionsInput)
            .HasMaxLength(4000);

        modelBuilder.Entity<ClassroomSession>()
            .Property(x => x.RemainingStudentsSerialized)
            .HasMaxLength(4000);

        modelBuilder.Entity<ClassroomSession>()
            .Property(x => x.SelectedStudentsHistorySerialized)
            .HasMaxLength(4000);

        modelBuilder.Entity<ClassroomSession>()
            .Property(x => x.ShuffledQuestionsSerialized)
            .HasMaxLength(8000);
    }
}
