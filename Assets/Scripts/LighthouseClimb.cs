using UnityEngine;

public static class LighthouseClimb
{
    public const int FloorCount = 4;
    public const string FloorKey = "lh_floor";
    public const string GoingUpKey = "lh_going_up";

    // Which of the 8 climb screens is showing: floor 1-4, seen while moving up or down.
    public static int Floor => Mathf.Clamp(GameState.Get(FloorKey, 1), 1, FloorCount);
    public static bool GoingUp => GameState.Get(GoingUpKey, true);

    // The climb is short at first and gets longer: one flight on Day 1, two on Day 2, three on
    // Day 3 until the scissors drop, then all four from there on. The missing flights are the
    // lowest ones, so floor 4 (the loose brick, the scissors) is always there.
    public static int FlightCount
    {
        get
        {
            int day = GameState.Get<int>("day", 1);
            if (day >= 4) return FloorCount;
            if (day == 3)
            {
                bool scissorsDropped = GameState.Get<bool>("scissorsDrop", false)
                    || GameState.Get<bool>("scissors_found", false);
                return scissorsDropped ? FloorCount : 3;
            }
            return day == 2 ? 2 : 1;
        }
    }

    // The first flight above the ground floor.
    public static int LowestFloor => FloorCount - FlightCount + 1;

    // Day 8: past the loose brick the stairs keep going, two flights more than there are, before
    // the light room. They're floors 2 and 3 over again (the same screens and art); this says which
    // extra flight he's on, or 0 on the real stairs.
    public static int ExtraFlight => GameState.Get(Day8.ExtraFlightKey, 0);

    public static void Reset()
    {
        EnterFromGround();
    }

    public static void EnterFromGround()
    {
        GameState.Set(FloorKey, LowestFloor);
        GameState.Set(GoingUpKey, true);
        GameState.Set(Day8.ExtraFlightKey, 0);
    }

    public static void EnterFromLightRoom()
    {
        GameState.Set(FloorKey, FloorCount);
        GameState.Set(GoingUpKey, false);
        GameState.Set(Day8.ExtraFlightKey, 0);
    }

    public static string StepUp()
    {
        if (ExtraFlight > 0)
        {
            if (ExtraFlight < Day8.ExtraFlights)
            {
                GameState.Set(Day8.ExtraFlightKey, ExtraFlight + 1);
                GameState.Set(FloorKey, Floor + 1);
                GameState.Set(GoingUpKey, true);
                return GameConsts.LHCLIMBSCENE;
            }

            // The last of them, and the light room at last
            GameState.Set(Day8.ExtraFlightKey, 0);
            GameState.Set(Day8.ExtraFlightsClimbedKey, true);
            return GameConsts.LHSCENE;
        }

        int next = Floor + 1;
        if (next > FloorCount)
        {
            if (Day8.ClimbHasExtraFlights)
            {
                // Where the light room should be, there's another flight
                GameState.Set(Day8.ExtraFlightKey, 1);
                GameState.Set(FloorKey, 2);
                GameState.Set(GoingUpKey, true);
                return GameConsts.LHCLIMBSCENE;
            }
            return GameConsts.LHSCENE;
        }

        GameState.Set(FloorKey, next);
        GameState.Set(GoingUpKey, true);
        return GameConsts.LHCLIMBSCENE;
    }

    public static string StepDown()
    {
        // Back down the extra flights, to the loose brick's
        if (ExtraFlight > 0)
        {
            int back = ExtraFlight - 1;
            GameState.Set(Day8.ExtraFlightKey, back);
            GameState.Set(FloorKey, back == 0 ? FloorCount : Floor - 1);
            GameState.Set(GoingUpKey, false);
            return GameConsts.LHCLIMBSCENE;
        }

        int next = Floor - 1;
        if (next < LowestFloor)
            return GameConsts.LHFLOORSCENE;

        GameState.Set(FloorKey, next);
        GameState.Set(GoingUpKey, false);
        return GameConsts.LHCLIMBSCENE;
    }
}
