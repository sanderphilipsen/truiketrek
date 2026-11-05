namespace VoetbalQuiz.Shared;

/// <summary>
/// De Groepschat: hoe een chat (<see cref="GroepschatData"/>) op het scherm komt. Gedeeld door de server (tijdens het
/// spelen en na afloop) en het admin-paneel (voorbeeld), zodat kleuren, citaten en reacties overal hetzelfde zijn.
/// </summary>
public static class ChatWeergave
{
    /// <summary>
    /// De eerste <paramref name="visible"/> berichten, zonder feit en zonder wie achter een bijnaam zit; met
    /// <paramref name="reveal"/> alles, met de echte ploeg (<see cref="ChatView.Reveal"/>). Een citaat verwijst altijd naar
    /// een eerder bericht, dus het toont nooit iets wat de speler nog niet zag.
    /// </summary>
    public static ChatView Build(GroepschatData d, int visible, bool reveal)
    {
        var messages = d.Messages ?? [];
        var colors = new Dictionary<string, int>();
        foreach (var m in messages)
            colors.TryAdd(Key(m.Sender), colors.Count % QuestionRules.GroepschatMessages);

        var count = reveal ? messages.Count : Math.Clamp(visible, 0, messages.Count);
        var shown = messages.Take(count).Select((m, i) =>
        {
            ChatCitaat? reply = m.ReplyTo is int r && r >= 1 && r <= i && messages[r - 1] is var q
                ? new ChatCitaat(q.Sender ?? "", Quote(q.Text), colors[Key(q.Sender)])
                : null;
            var reactions = (m.Reactions ?? []).Where(x => !string.IsNullOrWhiteSpace(x.Key) && x.Value > 0)
                .Take(QuestionRules.GroepschatMaxReactionKinds)
                .Select(x => new ChatReactie(x.Key, Math.Min(x.Value, QuestionRules.GroepschatMaxReactionCount))).ToList();
            return new ChatBericht(m.Sender ?? "", m.Text ?? "", colors[Key(m.Sender)],
                reveal && !string.IsNullOrWhiteSpace(m.Who) ? m.Who : null, reveal ? m.Fact : null,
                reply, reactions.Count > 0 ? reactions : null);
        }).ToList();
        return new ChatView(d.Group ?? "", shown, reveal ? d.Reveal : null);
    }

    /// <summary>Het begin van een bericht voor een citaat, op een woordgrens afgekapt.</summary>
    public static string Quote(string? text)
    {
        var t = (text ?? "").Trim();
        if (t.Length <= QuestionRules.GroepschatQuoteLength) return t;
        var cut = t.LastIndexOf(' ', QuestionRules.GroepschatQuoteLength);
        return t[..(cut > 20 ? cut : QuestionRules.GroepschatQuoteLength)].TrimEnd(',', '.', ':', ';') + "…";
    }

    private static string Key(string? sender) => (sender ?? "").Trim().ToLowerInvariant();
}
