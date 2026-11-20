using System.Text.Json;

namespace Game.Core.Dialogue;

/// <summary>A speaking character. Portraits live at assets/portraits/{Id}/{expression}.png.</summary>
public sealed record DialogueCharacter(string Id, string Name)
{
    public string PortraitPath(Expression expression) =>
        $"res://assets/portraits/{Id}/{expression.ToString().ToLowerInvariant()}.png";
}

/// <summary>All dialogue characters, from data/dialogue/characters.json.</summary>
public sealed class CharacterCatalog
{
    private readonly Dictionary<string, DialogueCharacter> _characters;

    public CharacterCatalog(IEnumerable<DialogueCharacter> characters) =>
        _characters = characters.ToDictionary(c => c.Id, StringComparer.Ordinal);

    public bool Contains(string id) => _characters.ContainsKey(id);

    public DialogueCharacter this[string id] =>
        _characters.TryGetValue(id, out var c) ? c : throw new KeyNotFoundException($"Unknown character '{id}'.");

    public static CharacterCatalog Parse(string json)
    {
        try
        {
            var file = JsonSerializer.Deserialize<CatalogFile>(json, JsonDefaults.Options);
            if (file?.Characters is not { Count: > 0 } list)
                throw new FormatException("Character catalog is empty.");
            if (list.Any(c => string.IsNullOrWhiteSpace(c.Id)))
                throw new FormatException("A character has no id.");
            if (list.GroupBy(c => c.Id).FirstOrDefault(g => g.Count() > 1) is { } dup)
                throw new FormatException($"Duplicate character id '{dup.Key}'.");
            return new CharacterCatalog(list.Select(c => new DialogueCharacter(c.Id!, c.Name ?? c.Id!)));
        }
        catch (JsonException ex)
        {
            throw new FormatException($"Character catalog JSON is invalid: {ex.Message}", ex);
        }
    }

    private sealed record CatalogFile(List<Entry>? Characters);
    private sealed record Entry(string? Id, string? Name);
}
