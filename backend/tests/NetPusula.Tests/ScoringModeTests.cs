using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NetPusula.Application.Auth;
using NetPusula.Domain;

namespace NetPusula.Tests;

public sealed class ScoringModeTests
{
    [Theory]
    [InlineData(10, 4, 6, ScoringMode.Penalized, 9)]
    [InlineData(10, 4, 6, ScoringMode.CorrectOnly, 10)]
    [InlineData(0, 20, 0, ScoringMode.Penalized, -5)]
    [InlineData(0, 20, 0, ScoringMode.CorrectOnly, 0)]
    [InlineData(0, 0, 20, ScoringMode.Penalized, 0)]
    [InlineData(0, 0, 20, ScoringMode.CorrectOnly, 0)]
    public void Calculates_mode(int correct, int wrong, int blank, ScoringMode mode, int expected) =>
        Assert.Equal(expected, NetCalculator.Calculate(correct, wrong, blank, 20,
            mode == ScoringMode.Penalized ? 4m : null, mode));

    [Fact]
    public void Rejects_invalid_mode_and_divisor_combinations()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => NetCalculator.Calculate(0, 0, 20, 20, null));
        foreach (var divisor in new[] { 0m, -4m })
            Assert.Throws<ArgumentOutOfRangeException>(() => NetCalculator.Calculate(0, 0, 20, 20, divisor));
        foreach (var divisor in new[] { 0m, 4m, 100000m })
            Assert.Throws<ArgumentException>(() => NetCalculator.Calculate(0, 0, 20, 20, divisor, ScoringMode.CorrectOnly));
        Assert.Throws<ArgumentOutOfRangeException>(() => NetCalculator.Calculate(0, 0, 20, 20, null, (ScoringMode)99));
        Assert.Throws<ArgumentOutOfRangeException>(() => NetCalculator.Calculate(0, 0, 0, 0, null, ScoringMode.CorrectOnly));
        Assert.Throws<ArgumentOutOfRangeException>(() => NetCalculator.Calculate(-1, 0, 0, 20, null, ScoringMode.CorrectOnly));
        Assert.Throws<ArgumentException>(() => NetCalculator.Calculate(20, 1, 0, 20, null, ScoringMode.CorrectOnly));
    }

    [Fact]
    public async Task Both_snapshots_survive_catalog_changes_and_database_reload()
    {
        await using var store = new TestDatabase();
        await using var db = store.CreateContext();
        var exam = await db.Exams.SingleAsync(e => e.Code == "ALES");
        var section = await db.ExamSections.FirstAsync(s => s.ExamId == exam.Id);
        var user = new User("scoring@example.test", "Scoring");
        var prep = new UserExam(user, exam, 50, new DateOnly(2027, 1, 1));
        var mock = new MockExam(prep, "Snapshot", DateTime.UtcNow);
        var old = new MockExamResult(mock, section, 10, 4, 36);
        section.ConfigureScoring(50, null, ScoringMode.CorrectOnly);
        var nextMock = new MockExam(prep, "Correct only", DateTime.UtcNow);
        var next = new MockExamResult(nextMock, section, 10, 4, 36);
        db.AddRange(user, prep, mock, old, nextMock, next);
        await db.SaveChangesAsync();
        section.ConfigureScoring(50, 3m);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        var rows = await db.MockExamResults.ToDictionaryAsync(r => r.Id);
        Assert.Equal(9m, rows[old.Id].Net);
        Assert.Equal(4m, rows[old.Id].PenaltyDivisorSnapshot);
        Assert.Equal(ScoringMode.Penalized, rows[old.Id].ScoringModeSnapshot);
        Assert.Equal(10m, rows[next.Id].Net);
        Assert.Null(rows[next.Id].PenaltyDivisorSnapshot);
        Assert.Equal(ScoringMode.CorrectOnly, rows[next.Id].ScoringModeSnapshot);
        rows[next.Id].SetAnswers(8, 6, 36);
        Assert.Equal(8m, rows[next.Id].Net);
        await Assert.ThrowsAsync<Microsoft.Data.Sqlite.SqliteException>(() => db.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE \"MockExamResults\" SET \"ScoringModeSnapshot\" = {99} WHERE \"Id\" = {next.Id}"));
        await Assert.ThrowsAsync<Microsoft.Data.Sqlite.SqliteException>(() => db.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE \"ExamSections\" SET \"PenaltyDivisor\" = NULL WHERE \"Id\" = {section.Id}"));
    }

    [Fact]
    public async Task Api_create_edit_list_dashboard_statistics_use_snapshot_and_decimal_strings()
    {
        await using var factory = new AuthApiFactory();
        using var client = factory.CreateClient();
        var register = await client.PostAsJsonAsync("/api/auth/register", new {
            displayName = "Scoring", email = "scoring-api@example.test", password = "Example password 42" });
        register.EnsureSuccessStatusCode();
        var auth = (await register.Content.ReadFromJsonAsync<AuthResponse>())!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);
        await using var db = factory.CreateDatabase();
        var exam = await db.Exams.SingleAsync(e => e.Code == "ALES");
        var sections = await db.ExamSections.Where(s => s.ExamId == exam.Id).OrderBy(s => s.Code).ToListAsync();
        sections[0].ConfigureScoring(50, null, ScoringMode.CorrectOnly);
        await db.SaveChangesAsync();
        (await client.PostAsJsonAsync("/api/user-exams", new {examId=exam.Id, targetNet=50, examDate="2027-12-01"})).EnsureSuccessStatusCode();
        var request = new { preparationId=(await db.UserExams.SingleAsync()).Id, name="Mixed", takenAt=DateOnly.FromDateTime(DateTime.UtcNow), results=sections.Select(s => new {
            examSectionId=s.Id, correctCount=10, wrongCount=4, blankCount=36 }).ToArray() };
        var create = await client.PostAsJsonAsync("/api/mock-exams", request);
        create.EnsureSuccessStatusCode();
        using var created = JsonDocument.Parse(await create.Content.ReadAsStringAsync());
        var id = created.RootElement.GetProperty("id").GetGuid();
        Assert.Equal("19", created.RootElement.GetProperty("totalNet").GetString());
        sections[0].ConfigureScoring(50, 2m);
        await db.SaveChangesAsync();
        (await client.PutAsJsonAsync($"/api/mock-exams/{id}", request)).EnsureSuccessStatusCode();
        foreach (var route in new[] { $"/api/mock-exams/{id}", "/api/mock-exams", "/api/dashboard", "/api/statistics?range=all" })
        {
            var response = await client.GetAsync(route); response.EnsureSuccessStatusCode();
            using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            var root = json.RootElement;
            var value = route.Contains("dashboard") || route.Contains("statistics")
                ? root.GetProperty("summary").GetProperty("latestNet")
                : route == "/api/mock-exams" ? root.GetProperty("items")[0].GetProperty("totalNet")
                : root.GetProperty("totalNet");
            Assert.Equal(JsonValueKind.String, value.ValueKind);
            Assert.Equal(19m, decimal.Parse(value.GetString()!, System.Globalization.CultureInfo.InvariantCulture));
        }
    }
}
