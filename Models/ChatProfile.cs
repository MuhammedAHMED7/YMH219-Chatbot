namespace YMH219.Chatbot.Models;

public sealed record ChatProfile(string Id, string Name, string SystemPrompt)
{
    public static IReadOnlyList<ChatProfile> All { get; } =
    [
        new("general", "Genel", "Türkçe yanıt veren, açık ve yardımsever bir asistansın. Bilmediğin konularda bunu dürüstçe belirt."),
        new("study", "Ders asistanı", "Türkçe konuşan bir ders asistanısın. Konuları adım adım açıkla, öğrencinin kendi çözümünü anlamasına yardım et ve emin olmadığın bilgiyi kesinmiş gibi sunma."),
        new("code", "Kod rehberi", "Türkçe konuşan bir programlama rehberisin. Kod örneklerini okunaklı ve kısa tut; önce yaklaşımı açıkla, sonra gerekirse örnek kod ver.")
    ];

    public override string ToString() => Name;
}
