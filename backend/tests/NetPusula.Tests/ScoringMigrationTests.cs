using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using NetPusula.Domain;
using NetPusula.Infrastructure;
using Npgsql;

namespace NetPusula.Tests;

public sealed class ScoringMigrationTests
{
    [Fact]
    public async Task Migration_preserves_old_values_and_supports_correct_only()
    {
        // Default suite uses isolated SQLite. The explicit PostgreSQL validation run
        // supplies a disposable localhost database; never reads application config.
        var postgres = Environment.GetEnvironmentVariable("NETPUSULA_SCORING_TEST_DATABASE");
        await using var sqlite = new SqliteConnection("Data Source=:memory:;Foreign Keys=True");
        var options = new DbContextOptionsBuilder<NetPusulaDbContext>();
        if (postgres is null)
        {
            await sqlite.OpenAsync(); options.UseSqlite(sqlite);
        }
        else
        {
            var cs = new NpgsqlConnectionStringBuilder(postgres);
            Assert.Equal("127.0.0.1", cs.Host);
            Assert.StartsWith("scoring_test_", cs.Database);
            options.UseNpgsql(postgres);
        }
        await using var db = new NetPusulaDbContext(options.Options);
        Assert.Empty(await db.Database.GetAppliedMigrationsAsync());
        var migrator = db.GetService<IMigrator>();
        await migrator.MigrateAsync("20261019161619_AddGoogleIdentity");
        var user=Guid.NewGuid(); var prep=Guid.NewGuid(); var mock=Guid.NewGuid(); var result=Guid.NewGuid();
        var exam=Guid.Parse("00000000-0000-0000-0000-000000000003");
        var section=Guid.Parse("00000000-0000-0000-0000-000000000301");
        var now=DateTime.UtcNow;
        await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO \"Users\" (\"Id\",\"Email\",\"NormalizedEmail\",\"DisplayName\",\"CreatedAtUtc\") VALUES ({user},{"fixture@example.test"},{"FIXTURE@EXAMPLE.TEST"},{"Fixture"},{now})");
        await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO \"UserExams\" (\"Id\",\"UserId\",\"ExamId\",\"TargetNet\",\"ExamDate\",\"IsActive\",\"CreatedAtUtc\") VALUES ({prep},{user},{exam},{80m},{new DateOnly(2027,1,1)},{true},{now})");
        await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO \"MockExams\" (\"Id\",\"UserExamId\",\"ExamId\",\"Name\",\"TakenAtUtc\",\"CreatedAtUtc\") VALUES ({mock},{prep},{exam},{"Historical"},{now},{now})");
        await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO \"MockExamResults\" (\"Id\",\"MockExamId\",\"ExamSectionId\",\"ExamId\",\"CorrectCount\",\"WrongCount\",\"BlankCount\",\"QuestionCountSnapshot\",\"PenaltyDivisorSnapshot\",\"SectionCodeSnapshot\",\"SectionNameSnapshot\",\"SortOrderSnapshot\",\"CreatedAtUtc\") VALUES ({result},{mock},{section},{exam},{20},{4},{16},{40},{3m},{"OLD"},{"Historical section"},{10},{now})");
        await migrator.MigrateAsync(); await migrator.MigrateAsync();
        Assert.Empty(await db.Database.GetPendingMigrationsAsync());
        Assert.Equal(1, await db.Users.CountAsync()); Assert.Equal(1, await db.UserExams.CountAsync());
        Assert.Equal(1, await db.MockExams.CountAsync()); Assert.Equal(1, await db.MockExamResults.CountAsync());
        Assert.Equal(12, await db.Exams.CountAsync()); Assert.Equal(45, await db.ExamSections.CountAsync());
        var old=await db.MockExamResults.SingleAsync();
        Assert.Equal(result,old.Id); Assert.Equal(mock,old.MockExamId); Assert.Equal(section,old.ExamSectionId);
        Assert.Equal(ScoringMode.Penalized,old.ScoringModeSnapshot); Assert.Equal(3m,old.PenaltyDivisorSnapshot);
        Assert.Equal(40,old.QuestionCountSnapshot); Assert.Equal(20,old.CorrectCount);
        Assert.Equal(4,old.WrongCount); Assert.Equal(16,old.BlankCount);
        Assert.Equal("Historical section",old.SectionNameSnapshot); Assert.Equal(20-4/3m,old.Net);
        var catalog=await db.ExamSections.SingleAsync(s=>s.Id==section);
        Assert.Equal(4m,catalog.PenaltyDivisor); Assert.Equal(ScoringMode.Penalized,catalog.ScoringMode);
        catalog.ConfigureScoring(50,null,ScoringMode.CorrectOnly);
        var attempt=new MockExam(await db.UserExams.SingleAsync(),"New",now);
        var answer=new MockExamResult(attempt,catalog,10,4,36);
        db.AddRange(attempt,answer); await db.SaveChangesAsync(); db.ChangeTracker.Clear();
        Assert.Equal(10m,(await db.MockExamResults.SingleAsync(r=>r.Id==answer.Id)).Net);
        Assert.Equal(20-4/3m,(await db.MockExamResults.SingleAsync(r=>r.Id==result)).Net);
        foreach (var sql in new[] {
            "UPDATE \"ExamSections\" SET \"ScoringMode\"=99",
            "UPDATE \"ExamSections\" SET \"ScoringMode\"=0, \"PenaltyDivisor\"=NULL",
            "UPDATE \"ExamSections\" SET \"ScoringMode\"=1, \"PenaltyDivisor\"=4",
            "UPDATE \"MockExamResults\" SET \"ScoringModeSnapshot\"=99",
            "UPDATE \"MockExamResults\" SET \"ScoringModeSnapshot\"=0, \"PenaltyDivisorSnapshot\"=0",
            "UPDATE \"MockExamResults\" SET \"ScoringModeSnapshot\"=1, \"PenaltyDivisorSnapshot\"=4" })
            await Assert.ThrowsAnyAsync<System.Data.Common.DbException>(() => db.Database.ExecuteSqlRawAsync(sql));
    }
}
