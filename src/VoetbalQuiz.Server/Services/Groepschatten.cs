using VoetbalQuiz.Shared;

namespace VoetbalQuiz.Server.Services;

/// <summary>
/// De Groepschat (backlog 050): een verzonnen chat van een ploeg, die om de <see cref="QuestionRules.GroepschatStepSeconds"/>
/// seconden een bericht bijgeeft. Hier staat wat het type eigen is: wat de speler ziet en de controles op de inhoud.
/// De klok, de punten en het beoordelen zijn die van de andere onthullende types (zie <see cref="QuestionRules.Reveals"/>).
/// </summary>
public static class Groepschatten
{
    /// <summary>
    /// De chat zoals de speler ze ziet. Tijdens het spelen enkel de eerste <paramref name="visible"/> berichten, zonder feit
    /// en zonder wie achter een bijnaam zit; na afloop (<paramref name="reveal"/>) alles, met de echte ploeg als groepsnaam.
    /// </summary>
    public static ChatView View(GroepschatData d, int visible, bool reveal) => ChatWeergave.Build(d, visible, reveal);

    /// <summary>
    /// De harde regels van een chat (zie backlog 050): precies 6 berichten met een afzender, een korte tekst en een feit; een
    /// bijnaam heeft iemand erachter, een rol niet; een echte bijnaam pas in bericht 5 of 6; en de naam van de ploeg (of een
    /// alias) staat in geen enkel bericht en niet in de groepsnaam.
    /// </summary>
    public static List<string> Problems(GroepschatData d)
    {
        var problems = new List<string>();
        void Check(bool ok, string message) { if (!ok) problems.Add(message); }

        Check(!string.IsNullOrWhiteSpace(d.Group), "Geef de chat een groepsnaam.");
        Check(!string.IsNullOrWhiteSpace(d.Answer), "Vul de ploeg in.");
        Check(!string.IsNullOrWhiteSpace(d.Season), "Vul het seizoen of toernooi in.");
        Check(!string.IsNullOrWhiteSpace(d.Reveal), "Vul de groepsnaam na afloop in (bv. \"🇧🇪 Rode Duivels – WK 2018\").");
        var messages = d.Messages ?? [];
        Check(messages.Count == QuestionRules.GroepschatMessages,
            $"Een chat heeft precies {QuestionRules.GroepschatMessages} berichten (nu {messages.Count}).");

        for (var i = 0; i < messages.Count; i++)
        {
            var m = messages[i];
            var n = i + 1;
            Check(!string.IsNullOrWhiteSpace(m.Sender), $"Bericht {n}: geef een afzender (een bijnaam of een rol).");
            Check(!string.IsNullOrWhiteSpace(m.Text), $"Bericht {n}: de tekst is leeg.");
            Check(!string.IsNullOrWhiteSpace(m.Fact), $"Bericht {n}: geef het feit achter het bericht.");
            Check(Length(m.Text) <= QuestionRules.GroepschatMaxText,
                $"Bericht {n}: hoogstens {QuestionRules.GroepschatMaxText} tekens (nu {Length(m.Text)}).");
            var nickname = string.IsNullOrWhiteSpace(m.Nickname) ? null : m.Nickname.Trim().ToLowerInvariant();
            Check(nickname is null or QuestionRules.GroepschatEcht or QuestionRules.GroepschatVerzonnen,
                $"Bericht {n}: een bijnaam is \"{QuestionRules.GroepschatEcht}\" of \"{QuestionRules.GroepschatVerzonnen}\".");
            Check((nickname is null) == string.IsNullOrWhiteSpace(m.Who),
                $"Bericht {n}: bij een bijnaam staat wie erachter zit, bij een rol niet.");
            Check(nickname != QuestionRules.GroepschatEcht || n >= QuestionRules.GroepschatEchtFrom,
                $"Bericht {n}: een echte bijnaam verraadt te veel; die mag pas vanaf bericht {QuestionRules.GroepschatEchtFrom}.");
            Check(m.ReplyTo is null || (m.ReplyTo >= 1 && m.ReplyTo < n),
                $"Bericht {n}: een antwoord verwijst naar een eerder bericht (1 tot {n - 1}).");
            var reactions = m.Reactions ?? [];
            Check(reactions.Count <= QuestionRules.GroepschatMaxReactionKinds,
                $"Bericht {n}: hoogstens {QuestionRules.GroepschatMaxReactionKinds} soorten reacties.");
            Check(reactions.All(r => !string.IsNullOrWhiteSpace(r.Key) && !r.Key.Any(char.IsLetterOrDigit)
                                     && r.Value is >= 1 and <= QuestionRules.GroepschatMaxReactionCount),
                $"Bericht {n}: een reactie is een emoji met een aantal van 1 tot {QuestionRules.GroepschatMaxReactionCount}.");
        }

        // Een echte bijnaam mag ook niet eerder vallen als @vermelding: "@Rom" in bericht 2 verraadt evenveel.
        var echt = messages.Where(m => string.Equals(m.Nickname?.Trim(), QuestionRules.GroepschatEcht, StringComparison.OrdinalIgnoreCase))
            .Select(m => m.Sender?.Trim() ?? "").Where(s => s.Length > 0).Distinct().ToList();
        for (var i = 0; i < Math.Min(messages.Count, QuestionRules.GroepschatEchtFrom - 1); i++)
            foreach (var name in echt.Where(s => (messages[i].Text ?? "").Contains("@" + s, StringComparison.OrdinalIgnoreCase)))
                problems.Add($"Bericht {i + 1} noemt @{name}; een echte bijnaam mag pas vanaf bericht {QuestionRules.GroepschatEchtFrom}.");

        var names = (d.Aliases ?? []).Prepend(d.Answer ?? "").Select(AnswerMatcher.Normalize).Where(a => a.Length > 0).Distinct().ToList();
        string? Leak(string? text) => names.FirstOrDefault(a => AnswerMatcher.Normalize(text).Contains(a));
        if (Leak(d.Group) is { } inGroup) problems.Add($"De groepsnaam verraadt de ploeg (\"{inGroup}\").");
        for (var i = 0; i < messages.Count; i++)
        {
            if (Leak(messages[i].Text) is { } leak)
                problems.Add($"Bericht {i + 1} verraadt de ploeg (\"{leak}\").");
            // De afzender staat ook op het scherm: "Clubfotograaf" verraadt bij Club Brugge evenveel als de tekst.
            if (Leak(messages[i].Sender) is { } inSender)
                problems.Add($"De afzender van bericht {i + 1} verraadt de ploeg (\"{inSender}\").");
        }

        // Wie achter een bijnaam zit, staat pas in de onthulling: een ander bericht mag die naam niet noemen.
        var whos = messages.Select(m => m.Who).Where(w => !string.IsNullOrWhiteSpace(w)).Select(w => w!).Distinct().ToList();
        for (var i = 0; i < messages.Count; i++)
            foreach (var who in whos.Where(w => AnswerMatcher.Normalize(messages[i].Text).Contains(AnswerMatcher.Normalize(w))))
                problems.Add($"Bericht {i + 1} noemt {who}, en die zit achter een bijnaam.");
        return problems;
    }

    /// <summary>Lengte in tekens zoals de speler ze ziet (een emoji telt als één).</summary>
    private static int Length(string? text) =>
        string.IsNullOrEmpty(text) ? 0 : new System.Globalization.StringInfo(text).LengthInTextElements;
}
