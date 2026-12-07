using Microsoft.EntityFrameworkCore;
using NetPusula.Domain;
namespace NetPusula.Infrastructure;

internal static class ExamProfileSeed
{
    private static Guid Id(int n) => Guid.Parse($"00000000-0000-0000-0000-{n:D12}");
    private static readonly DateTime Created=new(2026,12,7,0,0,0,DateTimeKind.Utc);
    private const string Source="https://dokuman.osym.gov.tr/pdfdokuman/2026/YKS/basvuru_kilavuz06022026.pdf";
    internal static void Configure(ModelBuilder model)
    {
        foreach(var (n,code,name) in new[] {(10,"TYT","YKS TYT"),(11,"AYT","YKS AYT"),(12,"YDT","YKS YDT")})
            model.Entity<Exam>().HasData(new {Id=Id(n),Code=code,Name=name,CategoryCode="YKS",CatalogVersion=1,
                SourceReference=Source,IsActive=true,IsSelectable=false,RequiresProfile=true,
                HasCompleteSectionConfiguration=true,UnavailableReason="ClientIntegrationRequired",SortOrder=n*10,CreatedAtUtc=Created});
        var tyt=new[] {
            ("TURKCE","Türkçe",40,"TURKCE","Türkçe"),
            ("TARIH","Tarih",5,"SOSYAL","Sosyal Bilimler"),
            ("COGRAFYA","Coğrafya",5,"SOSYAL","Sosyal Bilimler"),
            ("FELSEFE","Felsefe",5,"SOSYAL","Sosyal Bilimler"),
            ("DIN","Din Kültürü",5,"SOSYAL","Sosyal Bilimler"),
            ("MATEMATIK","Temel Matematik",40,"MATEMATIK","Temel Matematik"),
            ("FIZIK","Fizik",7,"FEN","Fen Bilimleri"),
            ("KIMYA","Kimya",7,"FEN","Fen Bilimleri"),
            ("BIYOLOJI","Biyoloji",6,"FEN","Fen Bilimleri"),
            ("ALTERNATIF_FELSEFE","Alternatif Felsefe",5,"SOSYAL","Sosyal Bilimler")};
        for(var i=0;i<tyt.Length;i++) Section(model,1001+i,10,tyt[i].Item1,tyt[i].Item2,tyt[i].Item3,tyt[i].Item4,tyt[i].Item5,i*10);
        Profile(model,10001,10,"GENEL","TYT",Enumerable.Range(1001,10).Select(n=>(n,n is 1005 or 1010 ? "DIN_ALTERNATIFI" : (string?)null)));
        var ayt=new[] {
            ("EDEBIYAT","Türk Dili ve Edebiyatı",24,"EDEBIYAT_SOSYAL1","Edebiyat – Sosyal Bilimler 1"),
            ("TARIH1","Tarih 1",10,"EDEBIYAT_SOSYAL1","Edebiyat – Sosyal Bilimler 1"),
            ("COGRAFYA1","Coğrafya 1",6,"EDEBIYAT_SOSYAL1","Edebiyat – Sosyal Bilimler 1"),
            ("TARIH2","Tarih 2",11,"SOSYAL2","Sosyal Bilimler 2"),
            ("COGRAFYA2","Coğrafya 2",11,"SOSYAL2","Sosyal Bilimler 2"),
            ("FELSEFE_GRUBU","Felsefe Grubu",12,"SOSYAL2","Sosyal Bilimler 2"),
            ("DIN","Din Kültürü",6,"SOSYAL2","Sosyal Bilimler 2"),
            ("MATEMATIK","Matematik",40,"MATEMATIK","Matematik"),
            ("FIZIK","Fizik",14,"FEN","Fen Bilimleri"),
            ("KIMYA","Kimya",13,"FEN","Fen Bilimleri"),
            ("BIYOLOJI","Biyoloji",13,"FEN","Fen Bilimleri"),
            ("ALTERNATIF_FELSEFE","Alternatif Felsefe Grubu",6,"SOSYAL2","Sosyal Bilimler 2")};
        for(var i=0;i<ayt.Length;i++) Section(model,1101+i,11,ayt[i].Item1,ayt[i].Item2,ayt[i].Item3,ayt[i].Item4,ayt[i].Item5,i*10);
        Profile(model,11001,11,"SAY","Sayısal",new[]{1108,1109,1110,1111}.Select(n=>(n,(string?)null)));
        Profile(model,11002,11,"EA","Eşit Ağırlık",new[]{1101,1102,1103,1108}.Select(n=>(n,(string?)null)));
        Profile(model,11003,11,"SOZ","Sözel",new[]{1101,1102,1103,1104,1105,1106,1107,1112}.Select(n=>(n,n is 1107 or 1112 ? "DIN_ALTERNATIFI" : (string?)null)));
        // Preserve historical placeholder 505; explicit options have distinct immutable identities.
        Section(model,510,5,"DIN","Din Kültürü",5,null,null,50);
        Section(model,511,5,"ALTERNATIF_FELSEFE","Alternatif Felsefe",5,null,null,50);
        Profile(model,5001,5,"GENEL","MSÜ",new[]{501,502,503,504,506,507,508,509,510,511}.Select(n=>(n,n is 510 or 511 ? "DIN_ALTERNATIFI" : (string?)null)),version:2);
        Section(model,1201,12,"YABANCI_DIL","Yabancı Dil Testi",80,null,null,10);
        var languages=new[]{("DE","Almanca"),("AR","Arapça"),("FR","Fransızca"),("EN","İngilizce"),("RU","Rusça"),
            ("FA","Farsça"),("EL","Yunanca"),("BG","Bulgarca"),("ES","İspanyolca"),("IT","İtalyanca")};
        for(var i=0;i<languages.Length;i++) {
            Profile(model,6001+i,6,languages[i].Item1,languages[i].Item2,new[]{(601,(string?)null)},languages[i].Item1,2);
            if(i<5) Profile(model,12001+i,12,languages[i].Item1,languages[i].Item2,new[]{(1201,(string?)null)},languages[i].Item1);
        }
    }
    private static void Section(ModelBuilder model,int id,int exam,string code,string name,int count,string? group,string? groupName,int order) =>
        model.Entity<ExamSection>().HasData(new {Id=Id(id),ExamId=Id(exam),Code=code,Name=name,QuestionCount=count,
            GroupCode=group,GroupName=groupName,SortOrder=order,ScoringMode=ScoringMode.Penalized,PenaltyDivisor=4m,IsActive=true,CreatedAtUtc=Created});
    private static void Profile(ModelBuilder model,int id,int exam,string code,string name,IEnumerable<(int Section,string? Group)> members,string? language=null,int version=1)
    {
        model.Entity<ExamProfile>().HasData(new {Id=Id(id),ExamId=Id(exam),Code=code,Name=name,LanguageCode=language,CatalogVersion=version,IsActive=true,CreatedAtUtc=Created});
        foreach(var m in members) model.Entity<ExamProfileSection>().HasData(new {ExamProfileId=Id(id),ExamId=Id(exam),ExamSectionId=Id(m.Section),AlternativeGroupCode=m.Group});
    }
}
