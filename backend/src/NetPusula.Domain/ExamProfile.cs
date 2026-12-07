namespace NetPusula.Domain;

public sealed class ExamProfile : Entity
{
    private ExamProfile() { }
    public Guid ExamId { get; private set; }
    public string Code { get; private set; } = null!;
    public string Name { get; private set; } = null!;
    public string? LanguageCode { get; private set; }
    public int CatalogVersion { get; private set; }
    public bool IsActive { get; private set; } = true;
}

// Null group means required; each named group requires exactly one member.
public sealed class ExamProfileSection
{
    public Guid ExamProfileId { get; private set; }
    public Guid ExamSectionId { get; private set; }
    public Guid ExamId { get; private set; }
    public string? AlternativeGroupCode { get; private set; }
}

public sealed record ProfileSectionChoice(Guid SectionId, int QuestionCount, string? AlternativeGroupCode);
public sealed record ProfileSelection(Guid ExamId, Guid ProfileId, int CatalogVersion,
    int QuestionCapacity, Guid[] SectionIds);

public static class ExamProfileRules
{
    public static ProfileSelection Resolve(ExamProfile profile, Guid examId,
        IReadOnlyCollection<ProfileSectionChoice> members, IReadOnlyCollection<Guid> alternatives)
    {
        if (profile.ExamId != examId || !profile.IsActive || members.Count == 0 ||
            members.Any(m => m.QuestionCount <= 0) || members.Select(m=>m.SectionId).Distinct().Count()!=members.Count)
            throw new ArgumentException("Invalid profile configuration.");
        if (alternatives.Count != alternatives.Distinct().Count()) throw new ArgumentException("Duplicate alternative.");
        var selected = members.Where(m=>m.AlternativeGroupCode is null).ToList();
        var allowed = new HashSet<Guid>();
        foreach (var group in members.Where(m=>m.AlternativeGroupCode is not null).GroupBy(m=>m.AlternativeGroupCode))
        {
            if (group.Select(m=>m.QuestionCount).Distinct().Count()!=1) throw new ArgumentException("Alternative capacities differ.");
            var choice = group.Where(m=>alternatives.Contains(m.SectionId)).ToList();
            if (choice.Count!=1) throw new ArgumentException("Select exactly one alternative per group.");
            selected.Add(choice[0]); allowed.Add(choice[0].SectionId);
        }
        if (!allowed.SetEquals(alternatives)) throw new ArgumentException("Unexpected alternative.");
        return new(examId,profile.Id,profile.CatalogVersion,selected.Sum(m=>m.QuestionCount),selected.Select(m=>m.SectionId).OrderBy(id=>id).ToArray());
    }
}
