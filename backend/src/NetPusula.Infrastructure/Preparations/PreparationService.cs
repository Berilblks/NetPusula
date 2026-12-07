using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using NetPusula.Application.Preparations;
using NetPusula.Domain;
using Npgsql;

namespace NetPusula.Infrastructure.Preparations;

public static class ExamTargetLimit
{
    public static async Task<decimal?> GetAsync(NetPusulaDbContext db, Exam exam, CancellationToken ct)
    {
        if (exam.RequiresProfile || !exam.HasCompleteSectionConfiguration) return null;
        var sections = await db.ExamSections.AsNoTracking().Where(x => x.ExamId == exam.Id).ToListAsync(ct);
        // Missing/retired/grouped configurations cannot safely claim a single complete total.
        return sections.Count > 0 && sections.All(x => x.IsActive && x.GroupCode == null)
            ? sections.Sum(x => (decimal)x.QuestionCount) : null;
    }
}

public sealed class PreparationService(NetPusulaDbContext db, TimeProvider clock) : IPreparationService
{
    public async Task<IReadOnlyList<PreparationDto>> ListAsync(Guid userId, CancellationToken ct)
    {
        var rows=await db.UserExams.AsNoTracking().Where(p=>p.UserId==userId)
            .OrderByDescending(p=>p.IsActive).ThenBy(p=>p.IsArchived).ThenByDescending(p=>p.CreatedAtUtc).ThenBy(p=>p.Id).ToListAsync(ct);
        var result=new List<PreparationDto>();
        foreach(var row in rows) result.Add(await DtoAsync(row,ct));
        return result;
    }
    public async Task<PreparationDto?> DetailAsync(Guid userId, Guid id, CancellationToken ct)
    {
        var row=await db.UserExams.AsNoTracking().SingleOrDefaultAsync(p=>p.Id==id && p.UserId==userId,ct);
        return row is null ? null : await DtoAsync(row,ct);
    }
    public async Task<PreparationResult> ChangeStateAsync(Guid userId, Guid id, PreparationAction action, CancellationToken ct)
    {
        try {
            await using var tx=await db.Database.BeginTransactionAsync(ct);
            if(await LockUserAsync(userId,ct) is null) return new(Failure:PreparationFailure.NotFound);
            var row=await db.UserExams.SingleOrDefaultAsync(p=>p.Id==id && p.UserId==userId,ct);
            if(row is null) return new(Failure:PreparationFailure.NotFound);
            switch(action) {
                case PreparationAction.Select:
                    if(row.IsArchived) return new(Failure:PreparationFailure.Conflict);
                    await SelectAsync(userId,row,ct); break;
                case PreparationAction.Archive: row.Archive(); break;
                case PreparationAction.Restore: row.Restore(); break;
                default: throw new ArgumentOutOfRangeException(nameof(action));
            }
            await db.SaveChangesAsync(ct); var dto=await DtoAsync(row,ct); await tx.CommitAsync(ct);return new(dto);
        }
        catch(DbUpdateException e) when(IsConflict(e.InnerException)) {return new(Failure:PreparationFailure.Conflict);}
        catch(DbException e) when(IsConflict(e)) {return new(Failure:PreparationFailure.Conflict);}
    }
    private async Task SelectAsync(Guid userId,UserExam row,CancellationToken ct)
    {
        var selected=await db.UserExams.SingleOrDefaultAsync(p=>p.UserId==userId && p.IsActive && p.Id!=row.Id,ct);
        if(selected is not null) {selected.Deactivate();await db.SaveChangesAsync(ct);}
        row.Select();
    }
    public async Task<PreparationDto?> ActiveAsync(Guid userId, CancellationToken ct)
    {
        var row = await db.UserExams.AsNoTracking().SingleOrDefaultAsync(x => x.UserId == userId && x.IsActive, ct);
        return row is null ? null : await DtoAsync(row, ct);
    }

    public async Task<PreparationResult> CreateAsync(Guid userId, CreatePreparationRequest request, CancellationToken ct)
    {
        try
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            var user = await LockUserAsync(userId, ct);
            if (user is null) return new(Failure: PreparationFailure.NotFound);
            var exam = await db.Exams.SingleOrDefaultAsync(x => x.Id == request.ExamId && x.IsActive, ct);
            if (exam is null) return new(Failure: PreparationFailure.NotFound);
            ProfileSelection? selection = null;
            if (exam.RequiresProfile) {
                if (request.ExamProfileId is not Guid profileId ||
                    (selection = await ExamProfileResolver.ResolveAsync(db,exam.Id,profileId,request.AlternativeSectionIds ?? [],ct)) is null)
                    return new(Failure:PreparationFailure.Validation,Errors:new() {["examProfileId"]=["Select a valid profile and exactly one option per alternative group."]});
            } else if(request.ExamProfileId is not null || request.AlternativeSectionIds is {Length:>0})
                return new(Failure:PreparationFailure.Validation,Errors:new() {["examProfileId"]=["This exam does not accept profile selections."]});
            if (!exam.IsSelectable || !exam.HasCompleteSectionConfiguration) return new(Failure: PreparationFailure.Conflict);
            var errors = PreparationRules.Validate(request.TargetNet, request.ExamDate,
                selection?.QuestionCapacity ?? await ExamTargetLimit.GetAsync(db, exam, ct), PreparationRules.Today(clock.GetUtcNow()));
            if (errors.Count > 0) return new(Failure: PreparationFailure.Validation, Errors: errors);
            // Exam + profile + immutable alternatives + exam date identifies a preparation period.
            // Targets are editable attributes, never a reason to silently create another period.
            var selectionJson=selection is null ? null : System.Text.Json.JsonSerializer.Serialize(selection.SectionIds);
            var duplicate=await db.UserExams.Where(p=>p.UserId==userId && p.ExamId==exam.Id &&
                p.ExamProfileId==request.ExamProfileId && p.ExamDate==request.ExamDate && p.SelectedSectionIdsJson==selectionJson)
                .OrderByDescending(p=>p.IsActive).ThenByDescending(p=>p.CreatedAtUtc).FirstOrDefaultAsync(ct);
            if(duplicate is not null) {
                if(duplicate.IsArchived || duplicate.TargetNet!=request.TargetNet) return new(Failure:PreparationFailure.Conflict);
                await SelectAsync(userId,duplicate,ct); await db.SaveChangesAsync(ct);
                var existingDto=await DtoAsync(duplicate,ct); await tx.CommitAsync(ct); return new(existingDto);
            }
            var current=await db.UserExams.SingleOrDefaultAsync(p=>p.UserId==userId && p.IsActive,ct);
            if(current is not null) {current.Deactivate();await db.SaveChangesAsync(ct);}
            var row = new UserExam(user, exam, request.TargetNet, request.ExamDate, selection);
            db.UserExams.Add(row);
            await db.SaveChangesAsync(ct);
            var dto = await DtoAsync(row, ct);
            await tx.CommitAsync(ct);
            return new(dto);
        }
        catch (DbUpdateException e) when (IsConflict(e.InnerException)) { return new(Failure: PreparationFailure.Conflict); }
        catch (DbException e) when (IsConflict(e)) { return new(Failure: PreparationFailure.Conflict); }
    }

    public async Task<PreparationResult> UpdateAsync(Guid userId, Guid id, UpdatePreparationRequest request, CancellationToken ct)
    {
        try
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            if (await LockUserAsync(userId, ct) is null) return new(Failure: PreparationFailure.NotFound);
            // Same response for nonexistent and somebody else's IDs; never reveal ownership.
            var row = await db.UserExams.SingleOrDefaultAsync(x => x.Id == id && x.UserId == userId, ct);
            if (row is null) return new(Failure: PreparationFailure.NotFound);
            if (row.IsArchived) return new(Failure: PreparationFailure.Conflict);
            var exam = await db.Exams.SingleAsync(x => x.Id == row.ExamId, ct);
            var errors = PreparationRules.Validate(request.TargetNet, request.ExamDate,
                row.ProfileQuestionCapacity ?? await ExamTargetLimit.GetAsync(db, exam, ct), PreparationRules.Today(clock.GetUtcNow()));
            if (errors.Count > 0) return new(Failure: PreparationFailure.Validation, Errors: errors);
            if (request.ExamDate != row.ExamDate && await db.UserExams.AnyAsync(p=>p.UserId==userId && p.Id!=row.Id &&
                p.ExamId==row.ExamId && p.ExamProfileId==row.ExamProfileId && p.SelectedSectionIdsJson==row.SelectedSectionIdsJson && p.ExamDate==request.ExamDate,ct))
                return new(Failure:PreparationFailure.Conflict);
            row.UpdateGoal(request.TargetNet, request.ExamDate);
            await db.SaveChangesAsync(ct);
            var dto = await DtoAsync(row, ct);
            await tx.CommitAsync(ct);
            return new(dto);
        }
        catch (DbUpdateException e) when (IsConflict(e.InnerException)) { return new(Failure: PreparationFailure.Conflict); }
        catch (DbException e) when (IsConflict(e)) { return new(Failure: PreparationFailure.Conflict); }
    }

    private async Task<User?> LockUserAsync(Guid userId, CancellationToken ct)
    {
        if (db.Database.IsNpgsql())
        {
            var users = await db.Users.FromSqlInterpolated($"SELECT * FROM \"Users\" WHERE \"Id\" = {userId} FOR UPDATE").ToListAsync(ct);
            return users.SingleOrDefault();
        }
        if (db.Database.ProviderName != "Microsoft.EntityFrameworkCore.Sqlite") throw new NotSupportedException("Unsupported preparation database provider.");
        // SQLite is test-only; its write transaction plus the partial unique index prevents double-active rows.
        return await db.Users.SingleOrDefaultAsync(x => x.Id == userId, ct);
    }
    private async Task<PreparationDto> DtoAsync(UserExam row, CancellationToken ct)
    {
        var exam = await db.Exams.AsNoTracking().SingleAsync(x => x.Id == row.ExamId, ct);
        var transition=exam.RequiresProfile && row.ExamProfileId is null ? "ProfileSelectionRequired" : exam.UnavailableReason;
        var canCreate=!row.IsArchived && exam.IsActive && exam.IsSelectable && exam.HasCompleteSectionConfiguration &&
            (!exam.RequiresProfile || row.ExamProfileId is not null);
        return new(row.Id, new(exam.Id, exam.Code, exam.Name, row.ProfileQuestionCapacity ?? await ExamTargetLimit.GetAsync(db, exam, ct)),
            row.TargetNet, row.ExamDate, row.CreatedAtUtc, row.UpdatedAtUtc, row.ExamProfileId,
            row.ProfileCatalogVersion, row.SelectedSectionIdsJson is null ? null : UserExam.ReadSelectedSections(row.SelectedSectionIdsJson),
            row.IsActive,row.IsArchived,transition,canCreate);
    }
    private static bool IsConflict(Exception? e) => e is PostgresException { SqlState: "23505" or "40001" or "40P01" }
        || (e is DbException && e.GetType().Name == "SqliteException" &&
            e.GetType().GetProperty("SqliteErrorCode")?.GetValue(e) is int code && code is 5 or 6 or 19);
}
