namespace NetPusula.Domain;

public sealed class UserExam : Entity
{
    private UserExam() { }
    public UserExam(User user, Exam exam, decimal targetNet, DateOnly examDate, ProfileSelection? selection = null)
    {
        ArgumentNullException.ThrowIfNull(user);
        ArgumentNullException.ThrowIfNull(exam);
        UserId = user.Id;
        ExamId = exam.Id;
        TargetNet = Guard.Score(targetNet);
        ExamDate = examDate;
        if (selection is not null) {
            if (selection.ExamId != exam.Id || selection.QuestionCapacity <= 0 || targetNet > selection.QuestionCapacity)
                throw new ArgumentException("Invalid preparation profile.");
            ExamProfileId = selection.ProfileId;
            ProfileCatalogVersion = selection.CatalogVersion;
            ProfileQuestionCapacity = selection.QuestionCapacity;
            SelectedSectionIdsJson = System.Text.Json.JsonSerializer.Serialize(selection.SectionIds);
        }
    }

    public Guid? ExamProfileId { get; private set; }
    public int? ProfileCatalogVersion { get; private set; }
    public int? ProfileQuestionCapacity { get; private set; }
    public string? SelectedSectionIdsJson { get; private set; }
    public static Guid[] ReadSelectedSections(string? json) => json is null ? [] : System.Text.Json.JsonSerializer.Deserialize<Guid[]>(json)!;
    public Guid UserId { get; private set; }
    public Guid ExamId { get; private set; }
    public decimal TargetNet { get; private set; }
    public DateOnly ExamDate { get; private set; }
    public bool IsArchived { get; private set; }
    // Compatibility name: IsActive means selected working context, not unarchived.
    public bool IsActive { get; private set; } = true;
    public void Deactivate() => IsActive = false;
    public void Select() {
        if (IsArchived) throw new InvalidOperationException("Restore before selecting.");
        IsActive = true;
    }
    public void Archive() { IsActive = false; IsArchived = true; }
    public void Restore() => IsArchived = false;
    public void UpdateGoal(decimal targetNet, DateOnly examDate)
    {
        if (IsArchived) throw new InvalidOperationException("Archived preparations cannot be edited.");
        if (targetNet <= 0 || targetNet > ProfileQuestionCapacity) throw new ArgumentOutOfRangeException(nameof(targetNet));
        TargetNet = Guard.Score(targetNet);
        ExamDate = examDate;
    }
}

