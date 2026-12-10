using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using NetPusula.Domain;
using NetPusula.Infrastructure;
using Npgsql;

namespace NetPusula.Tests;

public sealed class MultiPreparationMigrationTests
{
    [Fact]
    public async Task Archive_migration_preserves_selection_history_and_serializes_concurrent_writes()
    {
        // Default suite uses isolated SQLite. The explicit PostgreSQL validation run
        // supplies a disposable localhost database; never reads application config.
        var postgres = Environment.GetEnvironmentVariable("NETPUSULA_MULTI_TEST_DATABASE");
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
            Assert.StartsWith("multi_test_", cs.Database);
            options.UseNpgsql(postgres);
        }
        await using var db = new NetPusulaDbContext(options.Options);
        Assert.Empty(await db.Database.GetAppliedMigrationsAsync());
        var migrator = db.GetService<IMigrator>();
        await migrator.MigrateAsync("20261207160548_AddExamProfiles");
        var user=Guid.NewGuid(); var prep=Guid.NewGuid(); var mock=Guid.NewGuid(); var result=Guid.NewGuid();
        var exam=Guid.Parse("00000000-0000-0000-0000-000000000003");
        var section=Guid.Parse("00000000-0000-0000-0000-000000000301");
        var now=DateTime.UtcNow;
        await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO \"Users\" (\"Id\",\"Email\",\"NormalizedEmail\",\"DisplayName\",\"CreatedAtUtc\") VALUES ({user},{"fixture@example.test"},{"FIXTURE@EXAMPLE.TEST"},{"Fixture"},{now})");
        await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO \"UserExams\" (\"Id\",\"UserId\",\"ExamId\",\"TargetNet\",\"ExamDate\",\"IsActive\",\"CreatedAtUtc\") VALUES ({prep},{user},{exam},{80m},{new DateOnly(2027,1,1)},{true},{now})");
        await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO \"MockExams\" (\"Id\",\"UserExamId\",\"ExamId\",\"Name\",\"TakenAtUtc\",\"CreatedAtUtc\") VALUES ({mock},{prep},{exam},{"Historical"},{now},{now})");
        await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO \"MockExamResults\" (\"Id\",\"MockExamId\",\"ExamSectionId\",\"ExamId\",\"CorrectCount\",\"WrongCount\",\"BlankCount\",\"QuestionCountSnapshot\",\"PenaltyDivisorSnapshot\",\"ScoringModeSnapshot\",\"SectionCodeSnapshot\",\"SectionNameSnapshot\",\"SortOrderSnapshot\",\"CreatedAtUtc\") VALUES ({result},{mock},{section},{exam},{20},{4},{16},{40},{3m},{0},{"OLD"},{"Historical section"},{10},{now})");
        var legacyUser=Guid.NewGuid(); var legacyPrep=Guid.NewGuid(); var legacyExam=Guid.Parse("00000000-0000-0000-0000-000000000002");
        await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO \"Users\" (\"Id\",\"Email\",\"NormalizedEmail\",\"DisplayName\",\"CreatedAtUtc\") VALUES ({legacyUser},{"legacy@example.test"},{"LEGACY@EXAMPLE.TEST"},{"Legacy"},{now})");
        await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO \"UserExams\" (\"Id\",\"UserId\",\"ExamId\",\"TargetNet\",\"ExamDate\",\"IsActive\",\"CreatedAtUtc\") VALUES ({legacyPrep},{legacyUser},{legacyExam},{95m},{new DateOnly(2027,1,1)},{true},{now})");
        var oldInactive=Guid.NewGuid();
        await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO \"UserExams\" (\"Id\",\"UserId\",\"ExamId\",\"TargetNet\",\"ExamDate\",\"IsActive\",\"CreatedAtUtc\") VALUES ({oldInactive},{user},{exam},{70m},{new DateOnly(2026,1,1)},{false},{now})");
        var beforeIds = await db.Exams.Select(e=>e.Id).OrderBy(id=>id).ToListAsync();
        await migrator.MigrateAsync(); await migrator.MigrateAsync();
        if (postgres is not null) {
            var script = migrator.GenerateScript("20261207160548_AddExamProfiles", options:MigrationsSqlGenerationOptions.Idempotent);
            await using var connection = new NpgsqlConnection(postgres); await connection.OpenAsync();
            // History-guarded script must be a no-op on both repeated applications.
            await using var command = new NpgsqlCommand(script,connection);
            await command.ExecuteNonQueryAsync(); await command.ExecuteNonQueryAsync();
        }
        Assert.Equal(beforeIds, await db.Exams.Where(e=>beforeIds.Contains(e.Id)).Select(e=>e.Id).OrderBy(id=>id).ToListAsync());
        var legacy = await db.UserExams.SingleAsync(p=>p.Id==legacyPrep);
        Assert.Equal(legacyUser,legacy.UserId); Assert.Equal(legacyExam,legacy.ExamId); Assert.True(legacy.IsActive);
        Assert.Equal(95m,legacy.TargetNet);
        Assert.Null(legacy.ExamProfileId); Assert.Null(legacy.SelectedSectionIdsJson);
        Assert.Null((await db.MockExams.SingleAsync()).ExamProfileIdSnapshot);
        Assert.Equal(20,await db.ExamProfiles.CountAsync());
        await Assert.ThrowsAnyAsync<System.Data.Common.DbException>(()=>db.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE \"UserExams\" SET \"ExamProfileId\"={Guid.Parse("00000000-0000-0000-0000-000000011001")} WHERE \"Id\"={legacyPrep}"));
        Assert.False((await db.Exams.SingleAsync(e=>e.Id==legacyExam)).IsSelectable);
        Assert.Equal(3,await db.Exams.CountAsync(e=>e.CategoryCode=="KPSS" && e.IsSelectable));
        Assert.Equal(10,await db.Exams.CountAsync(e=>e.IsSelectable));
        Assert.Empty(await db.Database.GetPendingMigrationsAsync());
        Assert.Equal(2, await db.Users.CountAsync()); Assert.Equal(3, await db.UserExams.CountAsync());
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
        var yds=await db.ExamSections.SingleAsync(s=>s.ExamId==Guid.Parse("00000000-0000-0000-0000-000000000006"));
        Assert.Equal(ScoringMode.CorrectOnly,yds.ScoringMode); Assert.Null(yds.PenaltyDivisor);
        Assert.Equal(20,NetCalculator.Calculate(20,60,0,80,yds.PenaltyDivisor,yds.ScoringMode));

        Assert.True((await db.UserExams.SingleAsync(p=>p.Id==prep)).IsActive);
        Assert.False((await db.UserExams.SingleAsync(p=>p.Id==oldInactive)).IsActive);
        Assert.All(await db.UserExams.ToListAsync(),p=>Assert.False(p.IsArchived));
        await Assert.ThrowsAnyAsync<System.Data.Common.DbException>(()=>db.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE \"UserExams\" SET \"IsArchived\"=TRUE WHERE \"Id\"={prep}"));
        if(postgres is not null) {
            var request=new NetPusula.Application.Preparations.CreatePreparationRequest(Guid.Parse("00000000-0000-0000-0000-000000000004"),50,DateOnly.FromDateTime(DateTime.UtcNow.AddDays(90)));
            async Task<NetPusula.Application.Preparations.PreparationResult> Create() {
                await using var context=new NetPusulaDbContext(options.Options);
                return await new NetPusula.Infrastructure.Preparations.PreparationService(context,TimeProvider.System).CreateAsync(user,request,default);
            }
            var created=await Task.WhenAll(Enumerable.Range(0,4).Select(_=>Create()));
            Assert.All(created,r=>Assert.Equal(NetPusula.Application.Preparations.PreparationFailure.None,r.Failure));
            Assert.Single(created.Select(r=>r.Value!.Id).Distinct());
            var other=created[0].Value!.Id;
            async Task Select(Guid id) {
                await using var context=new NetPusulaDbContext(options.Options);
                var changed=await new NetPusula.Infrastructure.Preparations.PreparationService(context,TimeProvider.System)
                    .ChangeStateAsync(user,id,NetPusula.Application.Preparations.PreparationAction.Select,default);
                Assert.Equal(NetPusula.Application.Preparations.PreparationFailure.None,changed.Failure);
            }
            await Task.WhenAll(Enumerable.Range(0,8).Select(i=>Select(i%2==0?prep:other)));
            async Task Write() {
                await using var context=new NetPusulaDbContext(options.Options);
                var saved=await new NetPusula.Infrastructure.MockExams.MockExamService(context,TimeProvider.System).SaveAsync(user,null,
                    new NetPusula.Application.MockExams.SaveMockExamRequest("Concurrent",DateOnly.FromDateTime(DateTime.UtcNow),null,
                    [new(section,10,0),new(Guid.Parse("00000000-0000-0000-0000-000000000302"),10,0)],prep),default);
                Assert.Equal(NetPusula.Application.MockExams.MockFailure.None,saved.Failure);
                Assert.Equal(prep,saved.Value!.PreparationId);
            }
            await Task.WhenAll(Select(other),Write());
            db.ChangeTracker.Clear();
            Assert.Equal(1,await db.UserExams.CountAsync(p=>p.UserId==user && p.IsActive));
            Assert.Equal(2,await db.MockExams.CountAsync(m=>m.UserExamId==prep));
            Assert.Equal(20-4/3m,(await db.MockExamResults.SingleAsync(r=>r.Id==result)).Net);
        }
    }
}
