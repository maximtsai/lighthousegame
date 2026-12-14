using UnityEngine;

/// <summary>
/// Day 8 state shared between scenes. It starts as another care day (Day5's members cover it:
/// flowers first, then her treatment), until the lighthouse groans after the flowers. Once she's
/// tended he remembers it: the fish traps are crossed out for the lighthouse, which is taller now, two
/// flights more than it should be. On the way down the stairs never end (Day8Descent), and he runs
/// out swearing never to go back in.
/// </summary>
public static class Day8
{
    public const int Day = 8;
    public static bool IsToday => GameState.Get<int>("day") == Day;

    // The dream (her bed empty, something under his) has played, so Continue doesn't replay it
    public const string DreamSeenKey = "day8_dream_seen";
    // The lighthouse groaned as he came back from the field
    public const string CreakHeardKey = "day8_creak_heard";
    // First look at her: her legs have burst into worms
    public const string LegsSeenKey = "day8_legs_seen";
    // After her treatment he remembers the light and postpones checking the traps.
    public const string LighthouseRecalledKey = "day8_lighthouse_recalled";
    public const string LighthouseFirstLine = "The lighthouse first.";
    // First time in on the ground floor today
    public const string FloorSeenKey = "day8_lh_floor_seen";

    // Past the loose brick the stairs keep going: two more flights (floors 2 and 3's art again)
    // before the light room. LighthouseClimb keeps which one he's on, 0 when on the real stairs.
    public const int ExtraFlights = 2;
    public const string ExtraFlightKey = "lh_extra_flight";
    public const string ExtraFlightsClimbedKey = "day8_extra_flights_climbed";
    public const string BreathLineKey = "day8_breath_line";

    // He ran out of the lighthouse and won't go back in. Never reset: it holds for the rest of the game.
    public const string FledKey = "lighthouse_fled";
    public const string FledLineShownKey = "day8_fled_line_shown";
    public const string NotGoingBackLine = "I'm not going back in there.";

    public static bool Recalled => IsToday && GameState.Get<bool>(LighthouseRecalledKey, false);
    // Tended to her and remembered the lighthouse, but it's not fixed yet: it comes before the traps
    public static bool LighthouseOwed => Recalled && !GameState.Get<bool>("lighthouse_fixed", false);
    public static bool Fled => GameState.Get<bool>(FledKey, false);
    // Fixed it, and the only way out is the stairs down
    public static bool DescentDue => IsToday && GameState.Get<bool>("lighthouse_fixed", false) && !Fled;
    public static bool ClimbHasExtraFlights =>
        IsToday && !GameState.Get<bool>("lighthouse_fixed", false) && !GameState.Get<bool>(ExtraFlightsClimbedKey, false);
}
