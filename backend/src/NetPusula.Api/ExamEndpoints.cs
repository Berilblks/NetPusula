using Microsoft.EntityFrameworkCore;
using NetPusula.Application.Exams;
using NetPusula.Infrastructure;
using NetPusula.Infrastructure.Preparations;

namespace NetPusula.Api;

public static class ExamEndpoints
{
    public static void MapExamEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/exams").WithTags("Exams");
        group.MapGet("/", async (NetPusulaDbContext db, CancellationToken cancellationToken) =>
        {
            var exams = await db.Exams.AsNoTracking().Where(x => x.IsActive && x.IsSelectable && x.HasCompleteSectionConfiguration)
                .OrderBy(x => x.SortOrder).ThenBy(x => x.Code)
                .ToListAsync(cancellationToken);
            var result = new List<ExamDto>();
            foreach (var exam in exams)
                result.Add(new(exam.Id, exam.Code, exam.Name, exam.Description, exam.SortOrder,
                    await ExamTargetLimit.GetAsync(db, exam, cancellationToken), exam.CategoryCode, exam.CatalogVersion,
                    exam.SourceReference, exam.IsSelectable && exam.HasCompleteSectionConfiguration, exam.UnavailableReason, exam.RequiresProfile));
            return result;
        });

        group.MapGet("/{id:guid}", async (Guid id, NetPusulaDbContext db, CancellationToken cancellationToken) =>
        {
            var exam = await db.Exams.AsNoTracking().Where(x => x.Id == id && x.IsActive)
                .SingleOrDefaultAsync(cancellationToken);
            return exam is null ? Results.NotFound() : Results.Ok(new ExamDto(exam.Id, exam.Code, exam.Name,
                exam.Description, exam.SortOrder, await ExamTargetLimit.GetAsync(db, exam, cancellationToken), exam.CategoryCode, exam.CatalogVersion,
                    exam.SourceReference, exam.IsSelectable && exam.HasCompleteSectionConfiguration, exam.UnavailableReason, exam.RequiresProfile));
        });

        group.MapGet("/{id:guid}/profiles", async (Guid id, NetPusulaDbContext db, CancellationToken ct) =>
        {
            if (!await db.Exams.AnyAsync(e=>e.Id==id && e.IsActive,ct)) return Results.NotFound();
            var profiles=await db.ExamProfiles.AsNoTracking().Where(p=>p.ExamId==id && p.IsActive).OrderBy(p=>p.Code).ToListAsync(ct);
            var members=await (from m in db.ExamProfileSections.AsNoTracking()
                join s in db.ExamSections.AsNoTracking() on m.ExamSectionId equals s.Id
                where m.ExamId==id
                orderby s.SortOrder,s.Code
                select new {m.ExamProfileId,s.Id,s.QuestionCount,m.AlternativeGroupCode}).ToListAsync(ct);
            return Results.Ok(profiles.Select(p=> {
                var rows=members.Where(m=>m.ExamProfileId==p.Id).ToList();
                var capacity=rows.Where(m=>m.AlternativeGroupCode==null).Sum(m=>m.QuestionCount)
                    + rows.Where(m=>m.AlternativeGroupCode!=null).GroupBy(m=>m.AlternativeGroupCode).Sum(g=>g.First().QuestionCount);
                return new ExamProfileDto(p.Id,p.Code,p.Name,p.LanguageCode,p.CatalogVersion,capacity,
                    rows.Select(m=>new ProfileMemberDto(m.Id,m.QuestionCount,m.AlternativeGroupCode)).ToList());
            }));
        });

        group.MapGet("/{id:guid}/sections", async (Guid id, NetPusulaDbContext db, CancellationToken cancellationToken) =>
        {
            if (!await db.Exams.AnyAsync(x => x.Id == id && x.IsActive, cancellationToken))
                return Results.NotFound();
            var sections = await db.ExamSections.AsNoTracking().Where(x => x.ExamId == id && x.IsActive)
                .OrderBy(x => x.SortOrder).ThenBy(x => x.Code)
                .Select(x => new ExamSectionDto(x.Id, x.ExamId, x.Code, x.Name, x.GroupCode,
                    x.GroupName, x.QuestionCount, x.PenaltyDivisor, x.SortOrder, x.ScoringMode.ToString()))
                .ToListAsync(cancellationToken);
            return Results.Ok(sections);
        });
    }
}

