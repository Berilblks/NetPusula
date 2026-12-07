using Microsoft.EntityFrameworkCore;
using NetPusula.Domain;
namespace NetPusula.Infrastructure.Preparations;

public static class ExamProfileResolver
{
    public static async Task<ProfileSelection?> ResolveAsync(NetPusulaDbContext db, Guid examId, Guid profileId,
        IReadOnlyCollection<Guid> alternatives, CancellationToken ct)
    {
        if (alternatives.Count > 100) return null;
        var profile=await db.ExamProfiles.AsNoTracking().SingleOrDefaultAsync(p=>p.Id==profileId && p.ExamId==examId && p.IsActive,ct);
        if(profile is null) return null;
        var members=await (from m in db.ExamProfileSections.AsNoTracking()
            join s in db.ExamSections.AsNoTracking() on m.ExamSectionId equals s.Id
            where m.ExamProfileId==profileId
            select new {s.Id,s.QuestionCount,s.IsActive,m.AlternativeGroupCode}).ToListAsync(ct);
        if(members.Any(m=>!m.IsActive)) return null;
        try { return ExamProfileRules.Resolve(profile,examId,members.Select(m=>new ProfileSectionChoice(m.Id,m.QuestionCount,m.AlternativeGroupCode)).ToArray(),alternatives); }
        catch(ArgumentException) { return null; }
    }
}
