using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using NetPusula.Application.Auth;
using NetPusula.Application.Exams;
using NetPusula.Application.Preparations;
using NetPusula.Application.MockExams;
using NetPusula.Domain;

namespace NetPusula.Tests;

public sealed class ExamCatalogTests
{
    private static Guid Id(int n) => Guid.Parse($"00000000-0000-0000-0000-{n:D12}");
    [Theory]
    [InlineData(3, "ALES", 2, 100, true)]
    [InlineData(4, "DGS", 2, 100, true)]
    [InlineData(5, "MSU", 9, 120, true)]
    [InlineData(6, "YDS", 1, 80, true)]
    [InlineData(7, "KPSS_LISANS", 2, 120, true)]
    [InlineData(8, "KPSS_ONLISANS", 2, 120, true)]
    [InlineData(9, "KPSS_ORTAOGRETIM", 2, 120, true)]
    public async Task Catalog_has_stable_identity_counts_and_scoring(int number, string code, int count, int total, bool ready)
    {
        await using var store = new TestDatabase(); await using var db = store.CreateContext();
        var exam = await db.Exams.SingleAsync(e => e.Id == Id(number));
        Assert.Equal(code, exam.Code); Assert.Equal(ready, exam.IsSelectable);
        Assert.True(exam.HasCompleteSectionConfiguration);
        Assert.Equal(number >= 7 ? "KPSS" : code, exam.CategoryCode);
        Assert.Equal(number is 5 or 6 ? 2 : 1, exam.CatalogVersion); Assert.StartsWith("https://dokuman.osym.gov.tr/", exam.SourceReference);
        Assert.Equal(ready, exam.UnavailableReason is null);
        var sections = await db.ExamSections.Where(s => s.ExamId == exam.Id && s.Id != Id(510) && s.Id != Id(511)).OrderBy(s => s.SortOrder).ToListAsync();
        Assert.Equal(count, sections.Count); Assert.Equal(total, sections.Sum(s => s.QuestionCount));
        Assert.Equal(Enumerable.Range(1, count).Select(n => Id(number * 100 + n)), sections.Select(s => s.Id));
        Assert.All(sections, s => {
            Assert.Equal(number == 6 ? ScoringMode.CorrectOnly : ScoringMode.Penalized, s.ScoringMode);
            Assert.Equal(number == 6 ? (decimal?)null : 4m, s.PenaltyDivisor);
        });
        if (number == 5) {
            Assert.Equal(new[] {40,5,5,5,5,40,7,7,6}, sections.Select(s => s.QuestionCount));
            Assert.Single(sections, s => s.Code == "DIN_VEYA_FELSEFE");
        }
        if (number >= 7) Assert.Equal(new[] {60,60}, sections.Select(s => s.QuestionCount));
        if (number is 3 or 4 or 6) Assert.Equal(number == 6 ? 10m : 9m,
            NetCalculator.Calculate(10,4,sections[0].QuestionCount-14,sections[0].QuestionCount,sections[0].PenaltyDivisor,sections[0].ScoringMode));
    }

    [Fact]
    public async Task All_catalog_ids_are_unique_and_legacy_entries_are_preserved()
    {
        await using var store = new TestDatabase(); await using var db = store.CreateContext();
        var ids = (await db.Exams.Select(e => e.Id).ToListAsync()).Concat(await db.ExamSections.Select(s => s.Id).ToListAsync()).ToList();
        Assert.Equal(57, ids.Count); Assert.Equal(57, ids.Distinct().Count());
        foreach (var number in new[] {1,2}) {
            var exam = await db.Exams.SingleAsync(e => e.Id == Id(number));
            Assert.False(exam.IsSelectable); Assert.True(exam.IsActive);
            Assert.Equal("SubtypeSelectionRequired",exam.UnavailableReason);
        }
    }

    private static async Task<AuthResponse> Login(HttpClient client)
    {
        var response = await client.PostAsJsonAsync("/api/auth/register", new {
            displayName="Catalog fixture", email="catalog@example.test", password="Example password 42" });
        response.EnsureSuccessStatusCode();
        var auth = (await response.Content.ReadFromJsonAsync<AuthResponse>())!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);
        return auth;
    }

    [Theory]
    [InlineData(1)] [InlineData(2)] [InlineData(5)] [InlineData(6)]
    public async Task Unavailable_exam_cannot_replace_preparation_or_accept_new_mock_but_keeps_history(int number)
    {
        await using var factory = new AuthApiFactory(); using var client = factory.CreateClient();
        var auth = await Login(client);
        var date = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(30));
        await using var db = factory.CreateDatabase();
        var user = await db.Users.SingleAsync(u => u.Id == auth.User.Id);
        var exam = await db.Exams.SingleAsync(e => e.Id == Id(number));
        // Explicitly simulate an operational readiness gate; production catalog is now enabled.
        db.Entry(exam).Property(e=>e.IsSelectable).CurrentValue=false;
        db.Entry(exam).Property(e=>e.UnavailableReason).CurrentValue="ConfigurationUnavailable";
        // Represents a preparation made before the readiness gate existed.
        var prep = new UserExam(user, exam, 50, date); db.Add(prep);
        var section = await db.ExamSections.FirstOrDefaultAsync(s => s.ExamId == exam.Id);
        if (section is null) { section = new ExamSection(exam,"LEGACY","Historical fixture",50,4); db.Add(section); }
        var mock = new MockExam(prep,"Historical",DateTime.UtcNow.Date);
        var result = new MockExamResult(mock,section,1,0,section.QuestionCount-1);
        db.AddRange(mock,result); await db.SaveChangesAsync();
        var catalogue = (await client.GetFromJsonAsync<List<ExamDto>>("/api/exams"))!;
        Assert.DoesNotContain(catalogue, e => e.Id == exam.Id);
        var detail = (await client.GetFromJsonAsync<ExamDto>($"/api/exams/{exam.Id}"))!;
        Assert.False(detail.IsSelectable); Assert.NotNull(detail.UnavailableReason);
        Assert.Equal(number is 5 or 6 ? HttpStatusCode.BadRequest : HttpStatusCode.Conflict,(await client.PostAsJsonAsync("/api/user-exams",new CreatePreparationRequest(exam.Id,50,date))).StatusCode);
        Assert.Equal(prep.Id,(await client.GetFromJsonAsync<PreparationDto>("/api/user-exams/active"))!.Id);
        var request = new SaveMockExamRequest("Historical edit",DateOnly.FromDateTime(DateTime.UtcNow),null,
            [new MockResultRequest(section.Id,1,0)],prep.Id);
        Assert.Equal(HttpStatusCode.Conflict,(await client.PostAsJsonAsync("/api/mock-exams",request)).StatusCode);
        (await client.PutAsJsonAsync($"/api/mock-exams/{mock.Id}",request)).EnsureSuccessStatusCode();
        (await client.GetAsync($"/api/mock-exams/{mock.Id}")).EnsureSuccessStatusCode();
        db.ChangeTracker.Clear();
        Assert.Equal(exam.Id,(await db.UserExams.SingleAsync()).ExamId);
        Assert.Equal(1m,(await db.MockExamResults.SingleAsync()).Net);
    }

    [Theory]
    [InlineData(4,100)] [InlineData(7,120)] [InlineData(8,120)] [InlineData(9,120)]
    public async Task Ready_catalog_supports_limits_and_decimal_string_mock_contract(int number, int maximum)
    {
        await using var factory = new AuthApiFactory(); using var client = factory.CreateClient(); await Login(client);
        var exam = (await client.GetFromJsonAsync<ExamDto>($"/api/exams/{Id(number)}"))!;
        Assert.Equal(maximum,exam.MaximumTargetNet);
        var date = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(30));
        Assert.Equal(HttpStatusCode.BadRequest,(await client.PostAsJsonAsync("/api/user-exams",new CreatePreparationRequest(exam.Id,maximum+1,date))).StatusCode);
        (await client.PostAsJsonAsync("/api/user-exams",new CreatePreparationRequest(exam.Id,maximum,date))).EnsureSuccessStatusCode();
        var sections = (await client.GetFromJsonAsync<List<ExamSectionDto>>($"/api/exams/{exam.Id}/sections"))!;
        var request = new SaveMockExamRequest("Catalog",DateOnly.FromDateTime(DateTime.UtcNow),null,
            sections.Select(s => new MockResultRequest(s.Id,10,4)).ToList(),
            (await client.GetFromJsonAsync<PreparationDto>("/api/user-exams/active"))!.Id);
        var response = await client.PostAsJsonAsync("/api/mock-exams",request); response.EnsureSuccessStatusCode();
        using var json = System.Text.Json.JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("18",json.RootElement.GetProperty("totalNet").GetString());
        Assert.All(sections,s => Assert.Equal("Penalized",s.ScoringMode));
    }
}
