using Game.Core.Dialogue;
using Game.Core.Map;
using Game.Core.Session;

namespace Game.Core.Tests.Dialogue;

/// <summary>Validates the real data files in /data, so broken dialogue or maps fail the build, not the playtest.</summary>
public class ShippedDialogueTests
{
    private static string DataPath(params string[] parts)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "project.godot")))
            dir = dir.Parent;
        Assert.NotNull(dir);
        return Path.Combine([dir!.FullName, "data", .. parts]);
    }

    private static CharacterCatalog Cast() => CharacterCatalog.Parse(File.ReadAllText(DataPath("dialogue", "characters.json")));

    public static TheoryData<string> DialogueFiles()
    {
        var data = new TheoryData<string>();
        foreach (var f in Directory.GetFiles(DataPath("dialogue"), "*.json").Where(f => !f.EndsWith("characters.json")))
            data.Add(Path.GetFileName(f));
        return data;
    }

    [Theory]
    [MemberData(nameof(DialogueFiles))]
    public void EveryDialogueParsesAndRunsToTheEnd(string file)
    {
        var cast = Cast();
        var script = DialogueParser.Parse(File.ReadAllText(DataPath("dialogue", file)), cast);

        // Walk every choice branch on fresh flags to make sure each path terminates.
        for (int pick = 0; pick < DialogueParser.MaxChoices; pick++)
        {
            var runner = new DialogueRunner(script, cast, new FlagStore());
            for (int steps = 0; steps < 500 && !runner.IsFinished; steps++)
            {
                if (runner.Next() is ChoiceEvent c)
                    runner.Choose(Math.Min(pick, c.Options.Count - 1));
            }
            Assert.True(runner.IsFinished);
        }
    }

    [Fact]
    public void ElderIntro_ChangesOnRepeatVisits()
    {
        var cast = Cast();
        var script = DialogueParser.Parse(File.ReadAllText(DataPath("dialogue", "elder_intro.json")), cast);
        var flags = new FlagStore();

        string FirstLine()
        {
            var r = new DialogueRunner(script, cast, flags);
            while (true)
            {
                switch (r.Next())
                {
                    case LineEvent l: return l.Text;
                    case EndEvent: return "";
                }
            }
        }

        Assert.StartsWith("Ah, a traveler", FirstLine());
        Assert.True(flags.Get("elder_met"));
        Assert.StartsWith("Back again", FirstLine());
        flags.Set("elder_quest_accepted");
        Assert.StartsWith("Thank you", FirstLine());
    }

    [Fact]
    public void FieldMapParsesWithNpcsAndTriggers()
    {
        var tiles = TileCatalog.Parse(File.ReadAllText(DataPath("tiles.json")));
        var map = MapParser.Parse(File.ReadAllText(DataPath("maps", "field01.json")), tiles);
        Assert.Contains(map.Npcs, n => n.Id == "elder");
        Assert.Contains(map.Triggers, t => t.Flag == "seen_hill_overlook");
        Assert.NotEmpty(map.MonsterSpawns);
    }
}
