using UnityEngine;

/// <summary>
/// Day 5 state shared between scenes. She's in Camborne's bed with worms coming out of her legs:
/// tending to her comes first (MermaidScene's Day 5 treatment), then the day is spent on her
/// instead of the lighthouse. The work task gets swapped for collecting fish for her the first time
/// he steps outside, and the lighthouse door stays shut all day.
/// </summary>
public static class Day5
{
    public const int Day = 5;
    // Days 6 and 7 go the same way (each with its own treatment in MermaidScene), except that they
    // start with picking her flowers: the treatment ends by covering the smell with them. Day 8
    // starts the same, then turns back to the lighthouse once she's tended (see Day8). The "care
    // day" members below cover Days 5 to 8, the "flower day" ones Days 6 to 8.
    public const int LastCareDay = Day8.Day;
    public const int FirstFlowerDay = 6;
    // Set once "Do Your Job" has been crossed off for the fish traps (one key per day)
    public static string WorkReplacedKey => $"day{GameState.Get<int>("day")}_work_replaced";
    // Set (and written into the save) once the dream's scare has played, so Continue doesn't replay it
    public const string DreamSeenKey = "day5_dream_seen";

    public const string TendHerFirstLine = "She needs tending first.";
    // The fish net before she's been tended on Days 5 to 8
    public const string HerFirstLine = "Her first.";
    // Days 6 to 8: her treatment, the fish net and heading back in all wait on her flowers
    public const string FlowersFirstLine = "Her flowers first.";

    // The day the skin fish was last set aside for her at the fish net. The next morning's
    // treatment uses it (MiscObjectClick.ClickPartnerBed says so on the first click).
    public const string FishSetAsideKey = "fish_set_aside_day";
    // Bedroom exits are shut until she's tended; the first try gets its own line
    public const string LeaveBlockedKey = "day5_tried_to_leave";
    // The field has 10 flowers (7 healthy, 3 with bugs). Day 6's treatment has 10 spots to put them,
    // one each; Day 7's has 14 (Day 8 borrows it), so there each flower covers a little more of her.
    public const int FieldFlowers = 10;
    // How many flowers he kept for her in the field this morning (FlowerMinigame.KeptKey, which is
    // "flowers_day6_kept" on Day 6)
    public static int FlowersKeptToday => GameState.Get<int>(FlowerMinigame.KeptKey, 0);
    public static int FlowersKeptYesterday =>
        GameState.Get<int>(FlowerMinigame.KeptKeyFor(GameState.Get<int>("day") - 1), 0);
    public static bool IsFlowerDay
    {
        get
        {
            int day = GameState.Get<int>("day");
            return day >= FirstFlowerDay && day <= LastCareDay;
        }
    }
    // Days 6 to 8: he kept none of the flowers, so nothing went on her
    public static bool NoFlowersOnHer => IsFlowerDay && FlowersKeptToday <= 0;
    // Day 6: he gave her his breakfast (StoveScript), and the bowl sits by her bed
    public const string BreakfastForHerKey = "day6_breakfast_for_her";
    // How many times he's walked up to the lighthouse door today
    public static string DoorClicksKey => $"day{GameState.Get<int>("day")}_lighthouse_door_clicks";

    // Each click on the lighthouse door gets the next line, then the last one repeats. He talks
    // himself further out of it as the days go on.
    private static readonly string[] Day5DoorLines =
    {
        "She's waiting for me.",
        "It'll be fine for one night."
    };
    private static readonly string[] Day6DoorLines =
    {
        "She's waiting for me.",
        "It was fine last night.",
        "Nobody's out there anyway."
    };
    private static readonly string[] Day7DoorLines =
    {
        "She's waiting for me.",
        "Two nights.## Nothing happened.",
        "It doesn't need me."
    };
    private static readonly string[] Day8DoorLines =
    {
        "She's waiting for me.",
        "It's held up this long."
    };

    public static string NextLighthouseLine()
    {
        int day = GameState.Get<int>("day");
        string[] lines = day == Day ? Day5DoorLines : day == 6 ? Day6DoorLines
            : day == 7 ? Day7DoorLines : Day8DoorLines;
        int clicks = GameState.Get<int>(DoorClicksKey, 0);
        GameState.Set(DoorClicksKey, clicks + 1);
        return lines[Mathf.Min(clicks, lines.Length - 1)];
    }

    public static bool IsToday => GameState.Get<int>("day") == Day;
    public static bool IsCareDay
    {
        get
        {
            int day = GameState.Get<int>("day");
            return day >= Day && day <= LastCareDay;
        }
    }
    public static bool CareTreated => IsCareDay && GameState.Get<bool>(Day4Beach.MermaidTreatedKey, false);
    public static bool FlowersPicked => GameState.Get<bool>(FlowerMinigame.CompleteKey, false);

    // Both ways of clicking the net should point to the first unfinished chore.
    public static string FishingBlockedLine
    {
        get
        {
            if (IsFlowerDay && !FlowersPicked) return FlowersFirstLine;
            if (IsCareDay && !CareTreated) return HerFirstLine;
            if (Day8.LighthouseOwed) return Day8.LighthouseFirstLine;
            return null;
        }
    }
}
