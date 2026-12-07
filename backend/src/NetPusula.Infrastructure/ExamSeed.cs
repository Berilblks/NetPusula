using Microsoft.EntityFrameworkCore;
using NetPusula.Domain;

namespace NetPusula.Infrastructure;

// Versioned model-managed reference data: change this catalogue with a reviewed EF migration.
// Never delete/reassign existing IDs; deactivate retired configurations instead.
internal static class ExamSeed
{
    private static readonly DateTime Created = new(2026, 9, 29, 0, 0, 0, DateTimeKind.Utc);
    private static Guid Id(int value) => Guid.Parse($"00000000-0000-0000-0000-{value:D12}");

    internal static void Configure(ModelBuilder model)
    {
        var exams = new[]
        {
            (1, "YKS", "Yükseköğretim Kurumları Sınavı"),
            (2, "KPSS", "Kamu Personel Seçme Sınavı"),
            (3, "ALES", "Akademik Personel ve Lisansüstü Eğitimi Giriş Sınavı"),
            (4, "DGS", "Dikey Geçiş Sınavı"),
            (5, "MSU", "Millî Savunma Üniversitesi Askerî Öğrenci Aday Belirleme Sınavı"),
            (6, "YDS", "Yabancı Dil Bilgisi Seviye Tespit Sınavı"),
            (7, "KPSS_LISANS", "KPSS Lisans GY-GK"),
            (8, "KPSS_ONLISANS", "KPSS Ön Lisans GY-GK"),
            (9, "KPSS_ORTAOGRETIM", "KPSS Ortaöğretim GY-GK")
        };
        foreach (var (number, code, name) in exams)
            model.Entity<Exam>().HasData(new
            {
                Id = Id(number),
                Code = code,
                Name = name,
                IsActive = true,
                HasCompleteSectionConfiguration = number >= 3,
                CategoryCode = code.StartsWith("KPSS") ? "KPSS" : code,
                RequiresProfile = number is 5 or 6,
                CatalogVersion = number is 5 or 6 ? 2 : 1,
                SourceReference = Source(number),
                IsSelectable = number is 3 or 4 or 7 or 8 or 9,
                UnavailableReason = number switch { 1 or 2 => "SubtypeSelectionRequired", 5 or 6 => "ClientIntegrationRequired", _ => (string?)null },
                SortOrder = number * 10,
                CreatedAtUtc = Created
            });

        // ÖSYM 2026 ALES guide, sections 3.1 and 3.9; see docs/architecture.md.
        model.Entity<ExamSection>().HasData(
            new
            {
                Id = Id(301),
                ExamId = Id(3),
                Code = "SAYISAL",
                Name = "Sayısal",
                QuestionCount = 50,
                PenaltyDivisor = 4m,
                ScoringMode = ScoringMode.Penalized,
                SortOrder = 10,
                IsActive = true,
                CreatedAtUtc = Created
            },
            new
            {
                Id = Id(302),
                ExamId = Id(3),
                Code = "SOZEL",
                Name = "Sözel",
                QuestionCount = 50,
                PenaltyDivisor = 4m,
                ScoringMode = ScoringMode.Penalized,
                SortOrder = 20,
                IsActive = true,
                CreatedAtUtc = Created
            });
        foreach (var number in new[] { 7, 8, 9 })
        {
            Section(model, number * 100 + 1, number, "GY", "Genel Yetenek", 60, 10);
            Section(model, number * 100 + 2, number, "GK", "Genel Kültür", 60, 20);
        }
        Section(model, 401, 4, "SAYISAL", "Sayısal", 50, 10);
        Section(model, 402, 4, "SOZEL", "Sözel", 50, 20);
        var msu = new[] {
            ("TURKCE", "Türkçe", 40), ("TARIH", "Tarih", 5),
            ("COGRAFYA", "Coğrafya", 5), ("FELSEFE", "Felsefe", 5),
            ("DIN_VEYA_FELSEFE", "Din Kültürü / alternatif Felsefe", 5),
            ("MATEMATIK", "Temel Matematik", 40), ("FIZIK", "Fizik", 7),
            ("KIMYA", "Kimya", 7), ("BIYOLOJI", "Biyoloji", 6) };
        // One reserved alternative slot, not two cumulative sections. MSU stays unavailable.
        for (var i = 0; i < msu.Length; i++)
            Section(model, 501+i, 5, msu[i].Item1, msu[i].Item2, msu[i].Item3, (i+1)*10);
        Section(model, 601, 6, "YABANCI_DIL", "Yabancı Dil Testi", 80, 10, ScoringMode.CorrectOnly);
    }

    private static void Section(ModelBuilder model, int id, int exam, string code, string name,
        int count, int order, ScoringMode mode = ScoringMode.Penalized) =>
        model.Entity<ExamSection>().HasData(new {
            Id=Id(id), ExamId=Id(exam), Code=code, Name=name, QuestionCount=count,
            PenaltyDivisor=mode == ScoringMode.Penalized ? (decimal?)4m : null,
            ScoringMode=mode, SortOrder=order, IsActive=true, CreatedAtUtc=Created });

    private static string Source(int id) => "https://dokuman.osym.gov.tr/" + (id switch {
        1 => "pdfdokuman/2026/YKS/basvuru_kilavuz06022026.pdf",
        2 or 7 => "pdfdokuman/2026/KPSS/LISANS/kilavuz_Ld01072026.pdf",
        3 => "web/2026/10/basvuru-kilavuzu-pijez5-06105839.pdf",
        4 => "web/2026/7/genel-bilgiler-temel-lke-ve-kurallar-q1jd4s-30102212.pdf",
        5 => "pdfdokuman/2026/MSU/kilavuz_msd06012026.pdf",
        6 => "web/2026/9/basvuru-kilavuzu-8g5h1l-29160339.pdf",
        8 => "web/2026/8/basvuru-kilavuzu-fqs59p-13083438.pdf",
        9 => "web/2026/8/basvuru-kilavuzu-ci4pae-27090228.pdf",
        _ => throw new ArgumentOutOfRangeException(nameof(id)) });
}
