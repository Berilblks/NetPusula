using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NetPusula.Application.Auth;
using NetPusula.Application.Exams;
using NetPusula.Application.Preparations;
using NetPusula.Application.MockExams;
using NetPusula.Domain;
using NetPusula.Infrastructure.Preparations;
namespace NetPusula.Tests;

public sealed class ExamProfileTests
{
    private static Guid Id(int n)=>Guid.Parse($"00000000-0000-0000-0000-{n:D12}");
    [Theory]
    [InlineData(10,10001,1005,120)] [InlineData(10,10001,1010,120)]
    [InlineData(11,11001,0,80)] [InlineData(11,11002,0,80)]
    [InlineData(11,11003,1107,80)] [InlineData(11,11003,1112,80)]
    [InlineData(5,5001,510,120)] [InlineData(5,5001,511,120)]
    [InlineData(6,6001,0,80)] [InlineData(12,12001,0,80)]
    public async Task Profile_resolves_exact_capacity_and_single_alternative(int exam,int profile,int alternative,int total)
    {
        await using var store=new TestDatabase(); await using var db=store.CreateContext();
        var selected=await ExamProfileResolver.ResolveAsync(db,Id(exam),Id(profile),alternative==0 ? [] : [Id(alternative)],default);
        Assert.NotNull(selected); Assert.Equal(total,selected.QuestionCapacity);
        Assert.Equal(selected.SectionIds.Length,selected.SectionIds.Distinct().Count());
        var sections=await db.ExamSections.Where(s=>selected.SectionIds.Contains(s.Id)).ToListAsync();
        Assert.All(sections,s=>Assert.Equal(Id(exam),s.ExamId));
        if(exam==10) Assert.Equal(new[]{20,20,40,40},sections.GroupBy(s=>s.GroupCode).Select(g=>g.Sum(s=>s.QuestionCount)).Order());
        if(exam==11) {
            var expected=profile switch {11001=>new[]{"FEN","MATEMATIK"},11002=>new[]{"EDEBIYAT_SOSYAL1","MATEMATIK"},_=>new[]{"EDEBIYAT_SOSYAL1","SOSYAL2"}};
            Assert.Equal(expected,sections.Select(s=>s.GroupCode).Distinct().Order());
            Assert.All(sections.GroupBy(s=>s.GroupCode),g=>Assert.Equal(40,g.Sum(s=>s.QuestionCount)));
        }
        if(exam==5) Assert.DoesNotContain(Id(505),selected.SectionIds);
    }
    [Theory]
    [InlineData(10,11001,0)] // Foreign profile.
    [InlineData(10,10001,0)] // Missing choice.
    [InlineData(10,10001,510)] // Foreign choice.
    [InlineData(11,11001,1107)] // Option outside SAY.
    [InlineData(6,6001,601)] // Required section is not an alternative.
    public async Task Invalid_selections_are_rejected(int exam,int profile,int option)
    {
        await using var store=new TestDatabase(); await using var db=store.CreateContext();
        Assert.Null(await ExamProfileResolver.ResolveAsync(db,Id(exam),Id(profile),option==0?[]:[Id(option)],default));
    }
    [Fact]
    public async Task Double_and_duplicate_alternatives_are_rejected()
    {
        await using var store=new TestDatabase(); await using var db=store.CreateContext();
        foreach(var options in new[]{new[]{Id(1005),Id(1010)},new[]{Id(1005),Id(1005)}})
            Assert.Null(await ExamProfileResolver.ResolveAsync(db,Id(10),Id(10001),options,default));
    }
    [Fact]
    public async Task Languages_catalog_capacity_and_identifiers_are_deterministic()
    {
        await using var store=new TestDatabase(); await using var db=store.CreateContext();
        Assert.Equal(new[]{"AR","DE","EN","FR","RU"},await db.ExamProfiles.Where(p=>p.ExamId==Id(12)).OrderBy(p=>p.LanguageCode).Select(p=>p.LanguageCode).ToArrayAsync());
        Assert.Equal(new[]{"AR","BG","DE","EL","EN","ES","FA","FR","IT","RU"},await db.ExamProfiles.Where(p=>p.ExamId==Id(6)).OrderBy(p=>p.LanguageCode).Select(p=>p.LanguageCode).ToArrayAsync());
        foreach(var profile in await db.ExamProfiles.Where(p=>p.ExamId==Id(6)||p.ExamId==Id(12)).ToListAsync()) {
            var selected=await ExamProfileResolver.ResolveAsync(db,profile.ExamId,profile.Id,[],default);
            Assert.Equal(80,selected!.QuestionCapacity);
            var section=await db.ExamSections.SingleAsync(s=>s.Id==selected.SectionIds.Single());
            Assert.Equal(profile.ExamId==Id(6)?10m:9m,NetCalculator.Calculate(10,4,66,80,section.PenaltyDivisor,section.ScoringMode));
        }
        var ayt=await db.ExamProfileSections.Where(m=>m.ExamId==Id(11)).Select(m=>m.ExamSectionId).Distinct().ToListAsync();
        Assert.Equal(160,await db.ExamSections.Where(s=>ayt.Contains(s.Id)&&s.Id!=Id(1112)).SumAsync(s=>s.QuestionCount));
        var ids=(await db.Exams.Select(e=>e.Id).ToListAsync()).Concat(await db.ExamSections.Select(s=>s.Id).ToListAsync()).Concat(await db.ExamProfiles.Select(p=>p.Id).ToListAsync()).ToList();
        Assert.Equal(ids.Count,ids.Distinct().Count()); Assert.Equal(20,await db.ExamProfiles.CountAsync());
    }
    private static async Task<AuthResponse> Login(HttpClient c) {
        var response=await c.PostAsJsonAsync("/api/auth/register",new{displayName="Profile fixture",email="profile@example.test",password="Example password 42"});response.EnsureSuccessStatusCode();
        var auth=(await response.Content.ReadFromJsonAsync<AuthResponse>())!;
        c.DefaultRequestHeaders.Authorization=new AuthenticationHeaderValue("Bearer",auth.AccessToken);return auth;
    }
    [Theory]
    [InlineData(10,10001,1005)] [InlineData(11,11001,0)] [InlineData(12,12001,0)]
    [InlineData(5,5001,510)] [InlineData(6,6001,0)]
    public async Task Public_gate_stays_closed_even_with_valid_profile(int exam,int profile,int option)
    {
        await using var f=new AuthApiFactory();using var c=f.CreateClient();await Login(c);
        var catalogue=(await c.GetFromJsonAsync<List<ExamDto>>("/api/exams"))!;
        Assert.DoesNotContain(catalogue,e=>e.Id==Id(exam));
        var profiles=(await c.GetFromJsonAsync<List<ExamProfileDto>>($"/api/exams/{Id(exam)}/profiles"))!;
        Assert.Contains(profiles,p=>p.Id==Id(profile));
        var request=new CreatePreparationRequest(Id(exam),60,DateOnly.FromDateTime(DateTime.UtcNow.AddDays(30)),Id(profile),option==0?[]:[Id(option)]);
        Assert.Equal(HttpStatusCode.Conflict,(await c.PostAsJsonAsync("/api/user-exams",request)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,(await c.PostAsJsonAsync("/api/user-exams",request with {ExamProfileId=null})).StatusCode);
        await using var db=f.CreateDatabase();Assert.Empty(await db.UserExams.ToListAsync());
    }
    [Theory]
    [InlineData(11,11001,0,80)] [InlineData(10,10001,1010,120)]
    [InlineData(5,5001,511,120)] [InlineData(6,6004,0,80)] [InlineData(12,12004,0,80)]
    public async Task Future_enabled_flow_uses_profile_limits_exact_sets_and_immutable_snapshots(int exam,int profile,int option,int capacity)
    {
        await using var f=new AuthApiFactory();using var c=f.CreateClient();await Login(c);
        // Test-only opt-in. Production seed remains closed until Flutter integration.
        await using var db=f.CreateDatabase();var entity=await db.Exams.SingleAsync(e=>e.Id==Id(exam));
        db.Entry(entity).Property(e=>e.IsSelectable).CurrentValue=true;await db.SaveChangesAsync();
        var request=new CreatePreparationRequest(Id(exam),capacity,DateOnly.FromDateTime(DateTime.UtcNow.AddDays(30)),Id(profile),option==0?[]:[Id(option)]);
        Assert.Equal(HttpStatusCode.BadRequest,(await c.PostAsJsonAsync("/api/user-exams",request with {TargetNet=capacity+1})).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,(await c.PostAsJsonAsync("/api/user-exams",request with {ExamProfileId=Id(99999)})).StatusCode);
        var created=await c.PostAsJsonAsync("/api/user-exams",request);created.EnsureSuccessStatusCode();
        var prep=(await created.Content.ReadFromJsonAsync<PreparationDto>())!;
        Assert.Equal(Id(profile),prep.ExamProfileId);Assert.Equal(capacity,prep.Exam.MaximumTargetNet);
        Assert.Equal(prep.Id,(await (await c.PostAsJsonAsync("/api/user-exams",request)).Content.ReadFromJsonAsync<PreparationDto>())!.Id);
        var results=prep.SelectedSectionIds!.Select(id=>new MockResultRequest(id,0,1)).ToList();
        var mockRequest=new SaveMockExamRequest("Profile mock",DateOnly.FromDateTime(DateTime.UtcNow),null,results,prep.Id);
        var invalid=results.Append(new MockResultRequest(Id(301),0,0)).ToList();
        Assert.Equal(HttpStatusCode.BadRequest,(await c.PostAsJsonAsync("/api/mock-exams",mockRequest with {Results=invalid})).StatusCode);
        if(exam==11) {
            Assert.Equal(HttpStatusCode.BadRequest,(await c.PostAsJsonAsync("/api/mock-exams",mockRequest with {
                Results=results.Append(new MockResultRequest(Id(1101),0,0)).ToList()})).StatusCode);
        }
        if(option!=0) {
            var other=exam==10?1005:510;
            Assert.Equal(HttpStatusCode.BadRequest,(await c.PostAsJsonAsync("/api/mock-exams",mockRequest with {Results=results.Append(new MockResultRequest(Id(other),0,0)).ToList()})).StatusCode);
        }
        var saved=await c.PostAsJsonAsync("/api/mock-exams",mockRequest);saved.EnsureSuccessStatusCode();
        using var json=JsonDocument.Parse(await saved.Content.ReadAsStringAsync());var mockId=json.RootElement.GetProperty("id").GetGuid();
        Assert.Equal(JsonValueKind.String,json.RootElement.GetProperty("totalNet").ValueKind);
        var expected=exam==6?0m:-results.Count/4m;
        Assert.Equal(expected,decimal.Parse(json.RootElement.GetProperty("totalNet").GetString()!,System.Globalization.CultureInfo.InvariantCulture));
        var row=await db.MockExams.SingleAsync();Assert.Equal(Id(profile),row.ExamProfileIdSnapshot);
        Assert.Equal(prep.ProfileCatalogVersion,row.ProfileCatalogVersionSnapshot);
        Assert.Equal(prep.SelectedSectionIds,UserExam.ReadSelectedSections(row.SelectedSectionIdsSnapshot));
        Assert.Equal(HttpStatusCode.BadRequest,(await c.PutAsJsonAsync($"/api/user-exams/{prep.Id}",new UpdatePreparationRequest(capacity+1,request.ExamDate))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,(await c.PutAsJsonAsync($"/api/user-exams/{prep.Id}",new{targetNet=50,examDate=request.ExamDate,examProfileId=Id(11002)})).StatusCode);
        foreach(var route in new[]{"/api/dashboard","/api/statistics?range=all"}) {
            using var data=JsonDocument.Parse(await c.GetStringAsync(route));
            Assert.Equal(results.Count,data.RootElement.GetProperty("sections").GetArrayLength());
        }
        foreach(var section in await db.ExamSections.Where(s=>prep.SelectedSectionIds!.Contains(s.Id)).ToListAsync()) section.ConfigureScoring(section.QuestionCount,2m);
        await db.SaveChangesAsync();
        (await c.PutAsJsonAsync($"/api/mock-exams/{mockId}",mockRequest)).EnsureSuccessStatusCode();
        db.ChangeTracker.Clear();Assert.Equal(expected,(await db.MockExamResults.ToListAsync()).Sum(r=>r.Net));
    }

    [Fact]
    public async Task Different_language_creates_separate_history_and_relational_membership_rejects_cross_exam()
    {
        await using var f=new AuthApiFactory();using var c=f.CreateClient();await Login(c);
        await using var db=f.CreateDatabase();var exam=await db.Exams.SingleAsync(e=>e.Id==Id(6));
        db.Entry(exam).Property(e=>e.IsSelectable).CurrentValue=true;await db.SaveChangesAsync();
        var request=new CreatePreparationRequest(Id(6),70,DateOnly.FromDateTime(DateTime.UtcNow.AddDays(30)),Id(6004));
        var first=(await (await c.PostAsJsonAsync("/api/user-exams",request)).Content.ReadFromJsonAsync<PreparationDto>())!;
        var mock=await c.PostAsJsonAsync("/api/mock-exams",new SaveMockExamRequest("English",DateOnly.FromDateTime(DateTime.UtcNow),null,[new MockResultRequest(Id(601),10,4)],first.Id));
        mock.EnsureSuccessStatusCode();
        var second=(await (await c.PostAsJsonAsync("/api/user-exams",request with {ExamProfileId=Id(6001)})).Content.ReadFromJsonAsync<PreparationDto>())!;
        Assert.NotEqual(first.Id,second.Id);
        db.ChangeTracker.Clear();
        Assert.False((await db.UserExams.SingleAsync(p=>p.Id==first.Id)).IsActive);
        Assert.Equal(Id(6004),(await db.MockExams.SingleAsync()).ExamProfileIdSnapshot);
        using var stats=JsonDocument.Parse(await c.GetStringAsync("/api/statistics?range=all"));
        Assert.Equal(0,stats.RootElement.GetProperty("summary").GetProperty("attemptCount").GetInt32());
        await Assert.ThrowsAsync<Microsoft.Data.Sqlite.SqliteException>(()=>db.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE \"ExamProfileSections\" SET \"ExamSectionId\"={Id(301)} WHERE \"ExamProfileId\"={Id(6001)}"));
        await Assert.ThrowsAsync<Microsoft.Data.Sqlite.SqliteException>(()=>db.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE \"UserExams\" SET \"ExamProfileId\"={Id(11001)} WHERE \"Id\"={second.Id}"));
    }
}
