namespace NetPusula.Application.Exams;

public sealed record ExamDto(Guid Id, string Code, string Name, string? Description, int SortOrder,
    decimal? MaximumTargetNet = null, string? CategoryCode = null, int CatalogVersion = 0,
    string? SourceReference = null, bool IsSelectable = false, string? UnavailableReason = null, bool RequiresProfile = false);
public sealed record ExamSectionDto(Guid Id, Guid ExamId, string Code, string Name, string? GroupCode,
    string? GroupName, int QuestionCount, decimal? PenaltyDivisor, int SortOrder, string ScoringMode = "Penalized");


public sealed record ExamProfileDto(Guid Id, string Code, string Name, string? LanguageCode,
    int CatalogVersion, int QuestionCapacity, IReadOnlyList<ProfileMemberDto> Sections);
public sealed record ProfileMemberDto(Guid ExamSectionId, int QuestionCount, string? AlternativeGroupCode);
