using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NetPusula.Application.Auth;
using NetPusula.Application.Preparations;
using NetPusula.Application.MockExams;
using NetPusula.Domain;
namespace NetPusula.Tests;

public sealed class MultiPreparationTests
{
    private static Guid Id(int n)=>Guid.Parse($"00000000-0000-0000-0000-{n:D12}");
    private static DateOnly Date=>DateOnly.FromDateTime(DateTime.UtcNow.AddDays(60));
    private static async Task Login(HttpClient c,string email="multi@example.test") {
        var response=await c.PostAsJsonAsync("/api/auth/register",new{displayName="Multi",email,password="Example password 42"});response.EnsureSuccessStatusCode();
        var auth=(await response.Content.ReadFromJsonAsync<AuthResponse>())!;c.DefaultRequestHeaders.Authorization=new AuthenticationHeaderValue("Bearer",auth.AccessToken);
    }
    private static async Task<PreparationDto> Create(HttpClient c,int exam=3,int days=0) {
        var response=await c.PostAsJsonAsync("/api/user-exams",new CreatePreparationRequest(Id(exam),50,Date.AddDays(days)));response.EnsureSuccessStatusCode();return (await response.Content.ReadFromJsonAsync<PreparationDto>())!;
    }
    private static async Task State(HttpClient c,Guid id,string action)=>(await c.PostAsync($"/api/user-exams/{id}/{action}",null)).EnsureSuccessStatusCode();
    private static SaveMockExamRequest Mock(Guid prep,int section=301,int correct=10)=>new("Scoped",DateOnly.FromDateTime(DateTime.UtcNow),null,
        [new MockResultRequest(Id(section),correct,0),new MockResultRequest(Id(section+1),correct,0)],prep);
    [Fact]
    public async Task Multiple_periods_duplicate_policy_and_goal_updates_preserve_identity()
    {
        await using var f=new AuthApiFactory();using var c=f.CreateClient();await Login(c);
        var a=await Create(c);var b=await Create(c,4);var next=await Create(c,3,180);
        Assert.Equal(3,(await c.GetFromJsonAsync<List<PreparationDto>>("/api/user-exams"))!.Count);
        Assert.Equal(a.Id,(await Create(c)).Id); // Existing nonselected preparation is reused.
        Assert.Equal(a.Id,(await c.GetFromJsonAsync<PreparationDto>("/api/user-exams/selected"))!.Id);
        Assert.Equal(HttpStatusCode.Conflict,(await c.PostAsJsonAsync("/api/user-exams",new CreatePreparationRequest(Id(3),51,Date))).StatusCode);
        (await c.PutAsJsonAsync($"/api/user-exams/{b.Id}",new UpdatePreparationRequest(60,Date))).EnsureSuccessStatusCode();
        Assert.Equal(60,(await c.GetFromJsonAsync<PreparationDto>($"/api/user-exams/{b.Id}"))!.TargetNet);
        Assert.Equal(50,(await c.GetFromJsonAsync<PreparationDto>($"/api/user-exams/{a.Id}"))!.TargetNet);
        Assert.Equal(HttpStatusCode.Conflict,(await c.PutAsJsonAsync($"/api/user-exams/{next.Id}",new UpdatePreparationRequest(60,Date))).StatusCode);
        await using var db=f.CreateDatabase();Assert.Equal(3,await db.UserExams.CountAsync());Assert.Equal(1,await db.UserExams.CountAsync(p=>p.IsActive));
    }
    [Fact]
    public async Task Archive_selected_leaves_no_context_restore_does_not_select_and_history_is_readable()
    {
        await using var f=new AuthApiFactory();using var c=f.CreateClient();await Login(c);var a=await Create(c);
        var saved=await c.PostAsJsonAsync("/api/mock-exams",Mock(a.Id));saved.EnsureSuccessStatusCode();var detail=(await saved.Content.ReadFromJsonAsync<MockDetailDto>())!;
        await State(c,a.Id,"archive");await State(c,a.Id,"archive");
        Assert.Equal(HttpStatusCode.NoContent,(await c.GetAsync("/api/user-exams/active")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,(await c.GetAsync("/api/dashboard")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,(await c.GetAsync("/api/statistics?range=all")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,(await c.PostAsync($"/api/user-exams/{a.Id}/select",null)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,(await c.PostAsJsonAsync("/api/mock-exams",Mock(a.Id))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,(await c.PutAsJsonAsync($"/api/mock-exams/{detail.Id}",Mock(a.Id))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,(await c.DeleteAsync($"/api/mock-exams/{detail.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,(await c.PutAsJsonAsync($"/api/user-exams/{a.Id}",new UpdatePreparationRequest(70,Date))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,(await c.PostAsJsonAsync("/api/user-exams",new CreatePreparationRequest(Id(3),50,Date))).StatusCode);
        Assert.Single((await c.GetFromJsonAsync<MockPageDto>($"/api/mock-exams?preparationId={a.Id}"))!.Items);
        Assert.Equal(20,(await c.GetFromJsonAsync<MockDetailDto>($"/api/mock-exams/{detail.Id}"))!.TotalNet);
        await State(c,a.Id,"restore");await State(c,a.Id,"restore");
        Assert.Equal(HttpStatusCode.NoContent,(await c.GetAsync("/api/user-exams/selected")).StatusCode);
        await State(c,a.Id,"select");
        Assert.Equal(a.Id,(await c.GetFromJsonAsync<PreparationDto>("/api/user-exams/active"))!.Id);
    }
    [Fact]
    public async Task Explicit_write_target_does_not_follow_concurrently_changed_selection()
    {
        await using var f=new AuthApiFactory();using var c=f.CreateClient();await Login(c);var a=await Create(c);var b=await Create(c,4);
        // UI loaded A, another client selected B. The write still belongs to A.
        var response=await c.PostAsJsonAsync("/api/mock-exams",Mock(a.Id));response.EnsureSuccessStatusCode();
        Assert.Equal(a.Id,(await response.Content.ReadFromJsonAsync<MockDetailDto>())!.PreparationId);
        Assert.Empty((await c.GetFromJsonAsync<MockPageDto>("/api/mock-exams"))!.Items);
        foreach(var route in new[]{"/api/dashboard","/api/statistics?range=all"}) {
            using var empty=JsonDocument.Parse(await c.GetStringAsync(route));Assert.Equal(0,empty.RootElement.GetProperty("summary").GetProperty(route.Contains("dashboard")?"mockExamCount":"attemptCount").GetInt32());
        }
        await State(c,a.Id,"select");
        foreach(var route in new[]{"/api/dashboard","/api/statistics?range=all"}) {
            using var stats=JsonDocument.Parse(await c.GetStringAsync(route));Assert.Equal(1,stats.RootElement.GetProperty("summary").GetProperty(route.Contains("dashboard")?"mockExamCount":"attemptCount").GetInt32());
        }
        Assert.Equal(HttpStatusCode.BadRequest,(await c.PostAsJsonAsync("/api/mock-exams",Mock(a.Id) with {PreparationId=null})).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,(await c.PostAsJsonAsync("/api/mock-exams",Mock(b.Id))).StatusCode);
        var row=(await c.GetFromJsonAsync<MockPageDto>("/api/mock-exams"))!.Items.Single();
        Assert.Equal(HttpStatusCode.BadRequest,(await c.PutAsJsonAsync($"/api/mock-exams/{row.Id}",Mock(b.Id))).StatusCode);
    }
    [Fact]
    public async Task Owner_checks_cover_all_new_routes_and_writes()
    {
        await using var f=new AuthApiFactory();using var a=f.CreateClient();using var b=f.CreateClient();await Login(a);await Login(b,"other-multi@example.test");var prep=await Create(a);
        Assert.Empty((await b.GetFromJsonAsync<List<PreparationDto>>("/api/user-exams"))!);
        foreach(var id in new[]{prep.Id,Guid.NewGuid()}) {
            Assert.Equal(HttpStatusCode.NotFound,(await b.GetAsync($"/api/user-exams/{id}")).StatusCode);
            foreach(var action in new[]{"select","archive","restore"}) Assert.Equal(HttpStatusCode.NotFound,(await b.PostAsync($"/api/user-exams/{id}/{action}",null)).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound,(await b.PutAsJsonAsync($"/api/user-exams/{id}",new UpdatePreparationRequest(70,Date))).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound,(await b.GetAsync($"/api/mock-exams?preparationId={id}")).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound,(await b.PostAsJsonAsync("/api/mock-exams",Mock(id))).StatusCode);
        }
    }
    [Fact]
    public async Task New_routes_require_authentication()
    {
        await using var f=new AuthApiFactory();using var c=f.CreateClient();var id=Guid.NewGuid();
        foreach(var route in new[]{"/api/user-exams","/api/user-exams/selected",$"/api/user-exams/{id}"}) Assert.Equal(HttpStatusCode.Unauthorized,(await c.GetAsync(route)).StatusCode);
        foreach(var action in new[]{"select","archive","restore"}) Assert.Equal(HttpStatusCode.Unauthorized,(await c.PostAsync($"/api/user-exams/{id}/{action}",null)).StatusCode);
    }
    [Theory]
    [InlineData(1,"SubtypeSelectionRequired")] [InlineData(2,"SubtypeSelectionRequired")]
    [InlineData(5,"ProfileSelectionRequired")] [InlineData(6,"ProfileSelectionRequired")]
    public async Task Legacy_transition_is_explicit_and_selection_does_not_remap(int exam,string reason)
    {
        await using var f=new AuthApiFactory();using var c=f.CreateClient();await Login(c);
        await using var db=f.CreateDatabase();var user=await db.Users.SingleAsync();var catalog=await db.Exams.SingleAsync(e=>e.Id==Id(exam));
        var legacy=new UserExam(user,catalog,50,Date);db.Add(legacy);await db.SaveChangesAsync();
        var ready=await Create(c,3);await State(c,legacy.Id,"select");
        var active=(await c.GetFromJsonAsync<PreparationDto>("/api/user-exams/active"))!;
        Assert.Equal(legacy.Id,active.Id);Assert.Equal(Id(exam),active.Exam.Id);Assert.Equal(reason,active.TransitionState);Assert.False(active.CanCreateMock);
        Assert.Equal(HttpStatusCode.Conflict,(await c.PostAsJsonAsync("/api/mock-exams",Mock(legacy.Id))).StatusCode);
        Assert.NotEqual(ready.Id,active.Id);
    }
    [Fact]
    public async Task Tyt_ayt_coexist_with_distinct_profiles_and_concurrent_selection()
    {
        await using var f=new AuthApiFactory();using var c=f.CreateClient();await Login(c);
        await using(var db=f.CreateDatabase()) {foreach(var exam in await db.Exams.Where(e=>e.Id==Id(10)||e.Id==Id(11)).ToListAsync()) db.Entry(exam).Property(e=>e.IsSelectable).CurrentValue=true;await db.SaveChangesAsync();}
        var tyt=(await (await c.PostAsJsonAsync("/api/user-exams",new CreatePreparationRequest(Id(10),100,Date,Id(10001),[Id(1005)]))).Content.ReadFromJsonAsync<PreparationDto>())!;
        var ayt=(await (await c.PostAsJsonAsync("/api/user-exams",new CreatePreparationRequest(Id(11),70,Date,Id(11001)))).Content.ReadFromJsonAsync<PreparationDto>())!;
        Assert.NotEqual(tyt.Id,ayt.Id);Assert.Equal(120,tyt.Exam.MaximumTargetNet);Assert.Equal(80,ayt.Exam.MaximumTargetNet);
        var responses=await Task.WhenAll(Enumerable.Range(0,8).Select(i=>c.PostAsync($"/api/user-exams/{(i%2==0?tyt.Id:ayt.Id)}/select",null)));
        Assert.All(responses,r=>Assert.Contains(r.StatusCode,new[]{HttpStatusCode.OK,HttpStatusCode.Conflict}));
        await using var verify=f.CreateDatabase();Assert.Equal(1,await verify.UserExams.CountAsync(p=>p.IsActive));Assert.Equal(2,await verify.UserExams.CountAsync());
        var selected=(await c.GetFromJsonAsync<PreparationDto>("/api/user-exams/selected"))!;
        using var otherClient=f.CreateClient();otherClient.DefaultRequestHeaders.Authorization=c.DefaultRequestHeaders.Authorization;
        Assert.Equal(selected.Id,(await otherClient.GetFromJsonAsync<PreparationDto>("/api/user-exams/active"))!.Id);
    }
    [Fact]
    public async Task Database_rejects_archived_selected_row()
    {
        await using var store=new TestDatabase();await using var db=store.CreateContext();
        var user=new User("archive@example.test","Archive");var exam=await db.Exams.SingleAsync(e=>e.Id==Id(3));var prep=new UserExam(user,exam,50,Date);db.AddRange(user,prep);await db.SaveChangesAsync();
        await Assert.ThrowsAsync<Microsoft.Data.Sqlite.SqliteException>(()=>db.Database.ExecuteSqlInterpolatedAsync($"UPDATE \"UserExams\" SET \"IsArchived\"=TRUE WHERE \"Id\"={prep.Id}"));
    }
}
