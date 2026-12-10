using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using NetPusula.Application.Auth;
using NetPusula.Application.Exams;
using NetPusula.Application.Preparations;
using NetPusula.Application.MockExams;
namespace NetPusula.Tests;

public sealed class FlutterCatalogFlowTests
{
    private static Guid Id(int n) => Guid.Parse($"00000000-0000-0000-0000-{n:D12}");
    [Theory]
    [InlineData(3,0,0)] [InlineData(4,0,0)]
    [InlineData(7,0,0)] [InlineData(8,0,0)] [InlineData(9,0,0)]
    [InlineData(5,5001,511)] [InlineData(6,6004,0)]
    [InlineData(10,10001,1010)] [InlineData(11,11001,0)] [InlineData(12,12004,0)]
    public async Task Select_create_save_and_analytics_work_without_test_only_catalog_opt_in(int exam, int profile, int option)
    {
        await using var f = new AuthApiFactory(); using var c = f.CreateClient();
        await Login(c);
        var catalog = (await c.GetFromJsonAsync<List<ExamDto>>("/api/exams"))!;
        Assert.Equal(10,catalog.Count); Assert.Contains(catalog,e=>e.Id==Id(exam));
        var date = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(60));
        var request = new CreatePreparationRequest(Id(exam),60,date,profile==0?null:Id(profile),option==0?[]:[Id(option)]);
        var response = await c.PostAsJsonAsync("/api/user-exams",request); response.EnsureSuccessStatusCode();
        var prep = (await response.Content.ReadFromJsonAsync<PreparationDto>())!;
        Assert.True(prep.CanCreateMock); Assert.True(prep.IsSelected); Assert.Null(prep.TransitionState);
        var sections = (await c.GetFromJsonAsync<List<ExamSectionDto>>($"/api/exams/{Id(exam)}/sections"))!
            .Where(s=>profile==0 || prep.SelectedSectionIds!.Contains(s.Id)).ToList();
        var answers = sections.Select(s=>new MockResultRequest(s.Id,1,1)).ToList();
        var mock = await c.PostAsJsonAsync("/api/mock-exams",new SaveMockExamRequest("Integration",DateOnly.FromDateTime(DateTime.UtcNow),null,answers,prep.Id));
        mock.EnsureSuccessStatusCode(); var saved = (await mock.Content.ReadFromJsonAsync<MockDetailDto>())!;
        Assert.Equal(prep.Id,saved.PreparationId);
        Assert.Equal(sections.Count*(exam==6?1m:.75m),saved.TotalNet);
        foreach(var path in new[]{"/api/dashboard","/api/statistics?range=all"}) {
            using var json = JsonDocument.Parse(await c.GetStringAsync(path));
            var summary=json.RootElement.GetProperty("summary");
            Assert.Equal(1,summary.GetProperty(path.Contains("dashboard")?"mockExamCount":"attemptCount").GetInt32());
            Assert.Equal(JsonValueKind.String,summary.GetProperty("averageNet").ValueKind);
            Assert.Equal(sections.Count,json.RootElement.GetProperty("sections").GetArrayLength());
        }
    }
    [Fact]
    public async Task Tyt_ayt_tyt_switch_keeps_history_and_server_selection()
    {
        await using var f = new AuthApiFactory(); using var c=f.CreateClient(); await Login(c);
        var date=DateOnly.FromDateTime(DateTime.UtcNow.AddDays(60));
        async Task<PreparationDto> Create(int exam,int profile,int option) {
            var r=await c.PostAsJsonAsync("/api/user-exams",new CreatePreparationRequest(Id(exam),60,date,Id(profile),option==0?[]:[Id(option)]));
            r.EnsureSuccessStatusCode(); return (await r.Content.ReadFromJsonAsync<PreparationDto>())!;
        }
        var tyt=await Create(10,10001,1005);
        var saved=await c.PostAsJsonAsync("/api/mock-exams",new SaveMockExamRequest("TYT",DateOnly.FromDateTime(DateTime.UtcNow),null,
            tyt.SelectedSectionIds!.Select(id=>new MockResultRequest(id,1,0)).ToList(),tyt.Id));saved.EnsureSuccessStatusCode();
        var ayt=await Create(11,11002,0);
        Assert.Empty((await c.GetFromJsonAsync<MockPageDto>("/api/mock-exams"))!.Items);
        (await c.PostAsync($"/api/user-exams/{tyt.Id}/select",null)).EnsureSuccessStatusCode();
        Assert.Single((await c.GetFromJsonAsync<MockPageDto>("/api/mock-exams"))!.Items);
        using var restarted=f.CreateClient();restarted.DefaultRequestHeaders.Authorization=c.DefaultRequestHeaders.Authorization;
        Assert.Equal(tyt.Id,(await restarted.GetFromJsonAsync<PreparationDto>("/api/user-exams/selected"))!.Id);
        Assert.Equal(2,(await restarted.GetFromJsonAsync<List<PreparationDto>>("/api/user-exams"))!.Count);
        Assert.NotEqual(ayt.Id,tyt.Id);
    }
    private static async Task Login(HttpClient c) {
        var r=await c.PostAsJsonAsync("/api/auth/register",new{displayName="Integration",email="integration@example.test",password="Example password 42"});r.EnsureSuccessStatusCode();
        c.DefaultRequestHeaders.Authorization=new AuthenticationHeaderValue("Bearer",(await r.Content.ReadFromJsonAsync<AuthResponse>())!.AccessToken);
    }
}
