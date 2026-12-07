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
    public bool IsActive { get; private set; } = true;
    public void Deactivate() => IsActive = false;
    public void UpdateGoal(decimal targetNet, DateOnly examDate)
    {
        if (!IsActive) throw new InvalidOperationException("Historical preparations cannot be edited.");
        if (targetNet <= 0 || targetNet > ProfileQuestionCapacity) throw new ArgumentOutOfRangeException(nameof(targetNet));
        TargetNet = Guard.Score(targetNet);
        ExamDate = examDate;
    }
}

