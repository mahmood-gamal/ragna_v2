using System.Text.Json;

namespace Game.Core.Dialogue;

/// <summary>
/// Parses dialogue JSON:
/// <code>{ "id": "elder_intro", "commands": [ { "cmd": "say", "speaker": "elder", "text": "Hello." }, … ] }</code>
/// Commands: enter, exit, expression, say, choice, set_flag, if_flag, background, wait, label, goto, end.
/// Errors name the command index so data mistakes are quick to find.
/// </summary>
public static class DialogueParser
{
    public const int MinChoices = 2;
    public const int MaxChoices = 3;

    private static readonly JsonDocumentOptions DocOptions = new()
    {
        CommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    public static DialogueScript Parse(string json, CharacterCatalog? characters = null)
    {
        JsonDocument doc;
        try
        {
            doc = JsonDocument.Parse(json, DocOptions);
        }
        catch (JsonException ex)
        {
            throw new FormatException($"Dialogue JSON is invalid: {ex.Message}", ex);
        }

        using (doc)
        {
            var root = doc.RootElement;
            string id = Str(root, "id") ?? "dialogue";
            if (!root.TryGetProperty("commands", out var list) || list.ValueKind != JsonValueKind.Array || list.GetArrayLength() == 0)
                throw new FormatException($"Dialogue '{id}' has no commands.");

            var commands = new List<DialogueCommand>();
            int index = 0;
            foreach (var element in list.EnumerateArray())
            {
                try
                {
                    commands.Add(ParseCommand(element));
                }
                catch (FormatException ex)
                {
                    throw new FormatException($"Dialogue '{id}', command #{index}: {ex.Message}", ex);
                }
                index++;
            }

            var script = new DialogueScript(id, commands);
            foreach (var label in script.ReferencedLabels())
            {
                if (!script.Labels.ContainsKey(label))
                    throw new FormatException($"Dialogue '{id}': label '{label}' is used but never defined.");
            }
            if (characters is not null)
            {
                foreach (var c in script.ReferencedCharacters())
                {
                    if (!characters.Contains(c))
                        throw new FormatException($"Dialogue '{id}': unknown character '{c}'.");
                }
            }
            return script;
        }
    }

    private static DialogueCommand ParseCommand(JsonElement e)
    {
        if (e.ValueKind != JsonValueKind.Object)
            throw new FormatException("Each command must be an object.");
        string cmd = Str(e, "cmd") ?? throw new FormatException("Missing \"cmd\".");

        return cmd switch
        {
            "enter" => new EnterCommand(
                Required(e, "character"),
                ParseEnum(Str(e, "slot") ?? "left", "slot", SlotNames),
                ParseEnum(Str(e, "expression") ?? "neutral", "expression", ExpressionNames),
                Bool(e, "flip") ?? false,
                ParseEnum(Str(e, "transition") ?? "slide", "transition", TransitionNames)),
            "exit" => new ExitCommand(
                Required(e, "character"),
                ParseEnum(Str(e, "transition") ?? "fade", "transition", TransitionNames)),
            "expression" => new ExpressionCommand(
                Required(e, "character"),
                ParseEnum(Required(e, "expression"), "expression", ExpressionNames)),
            "say" => new SayCommand(Str(e, "speaker"), Required(e, "text")),
            "choice" => ParseChoice(e),
            "set_flag" => new SetFlagCommand(Required(e, "flag"), Bool(e, "value") ?? true),
            "if_flag" => new IfFlagCommand(Required(e, "flag"), Bool(e, "value") ?? true, Required(e, "goto"), Str(e, "else")),
            "background" => ParseBackground(e),
            "wait" => new WaitCommand(Number(e, "seconds") is { } s and >= 0 ? s : throw new FormatException("wait needs \"seconds\" >= 0.")),
            "label" => new LabelCommand(Required(e, "name")),
            "goto" => new GotoCommand(Required(e, "label")),
            "end" => new EndCommand(),
            "shop" => new ShopCommand(Required(e, "shop")),
            _ => throw new FormatException($"Unknown command '{cmd}'."),
        };
    }

    private static ChoiceCommand ParseChoice(JsonElement e)
    {
        if (!e.TryGetProperty("options", out var opts) || opts.ValueKind != JsonValueKind.Array)
            throw new FormatException("choice needs an \"options\" array.");
        var options = opts.EnumerateArray()
            .Select(o => new ChoiceOption(Required(o, "text"), Str(o, "goto"), Str(o, "setFlag")))
            .ToList();
        if (options.Count is < MinChoices or > MaxChoices)
            throw new FormatException($"choice needs {MinChoices}–{MaxChoices} options, got {options.Count}.");
        return new ChoiceCommand(options);
    }

    private static BackgroundCommand ParseBackground(JsonElement e)
    {
        var mode = ParseEnum(Str(e, "mode") ?? "world", "mode", BackgroundNames);
        string? image = Str(e, "image");
        if (mode == BackgroundMode.Image && string.IsNullOrWhiteSpace(image))
            throw new FormatException("background mode \"image\" needs an \"image\" path.");
        return new BackgroundCommand(mode, image);
    }

    private static readonly Dictionary<string, PortraitSlot> SlotNames = new(StringComparer.OrdinalIgnoreCase)
    {
        ["farLeft"] = PortraitSlot.FarLeft, ["far_left"] = PortraitSlot.FarLeft,
        ["left"] = PortraitSlot.Left, ["right"] = PortraitSlot.Right,
        ["farRight"] = PortraitSlot.FarRight, ["far_right"] = PortraitSlot.FarRight,
    };

    private static readonly Dictionary<string, Expression> ExpressionNames =
        Enum.GetValues<Expression>().ToDictionary(v => v.ToString(), v => v, StringComparer.OrdinalIgnoreCase);

    private static readonly Dictionary<string, PortraitTransition> TransitionNames =
        Enum.GetValues<PortraitTransition>().ToDictionary(v => v.ToString(), v => v, StringComparer.OrdinalIgnoreCase);

    private static readonly Dictionary<string, BackgroundMode> BackgroundNames =
        Enum.GetValues<BackgroundMode>().ToDictionary(v => v.ToString(), v => v, StringComparer.OrdinalIgnoreCase);

    private static T ParseEnum<T>(string value, string field, Dictionary<string, T> names) =>
        names.TryGetValue(value, out var v) ? v
            : throw new FormatException($"Unknown {field} '{value}' (expected {string.Join(", ", names.Keys)}).");

    private static string Required(JsonElement e, string name) =>
        Str(e, name) is { Length: > 0 } s ? s : throw new FormatException($"Missing \"{name}\".");

    private static string? Str(JsonElement e, string name) =>
        e.TryGetProperty(name, out var p) && p.ValueKind == JsonValueKind.String ? p.GetString() : null;

    private static bool? Bool(JsonElement e, string name) =>
        e.TryGetProperty(name, out var p) && p.ValueKind is JsonValueKind.True or JsonValueKind.False ? p.GetBoolean() : null;

    private static float? Number(JsonElement e, string name) =>
        e.TryGetProperty(name, out var p) && p.ValueKind == JsonValueKind.Number ? p.GetSingle() : null;
}
