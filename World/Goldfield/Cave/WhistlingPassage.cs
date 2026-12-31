using fire_ash_server.Enums;
using fire_ash_server.Props;

namespace fire_ash_server.World.Goldfield.Cave
{
    internal static class WhistlingPassage
    {
        public static Room Create()
        {
            Room gullet = new Room(RoomKey.ThievesGullet, "Whistling Passage",
                "A narrow passage slopes down from a flight of clay steps to a road of wooden planks. " +
                "A dozen green bottles are set into the rock above the first plank. " +
                "A cold draught whistles across their open mouths.")
            { Light = Light.Darkness };

            gullet.OnEnterEvent = soul =>
            {
                Character bard = soul.Character;
                if (!soul.IsDaemon || bard.BehaviorKey != BehaviorKey.InnBard ||
                    !gullet.Exits.Any(exit => exit.GoToRoom == bard.LastRoom) ||
                    bard.HasFlag(FlagKey.FelendrikAnsweredGulletBottle, gullet.Id))
                    return;

                bard.AddFlag(new Flag(FlagKey.FelendrikAnsweredGulletBottle, gullet.Id));
                bard.BroadcastToSoulsInRoom(
                    $"A bottle whistles twice in the draught. {bard.Name} answers with a single low note, then falls quiet.");
                Character? leader = bard.FindLeader();
                bool knowsWhistle = leader?.CurrentRoom == gullet &&
                    leader.HasFlag(FlagKey.HeardFelendrikWhistleStory, bard.Id);
                bard.Speak(knowsWhistle
                    ? "For a moment, I thought it was her."
                    : "Sorry. I thought that was someone.");
            };

            return gullet;
        }

        public static void AddExits(Room gullet, Room goldfieldCave, Room toll)
        {
            gullet.AddExit(new Exit(
                "At the top of the slope",
                "Clay steps lead into a small cave. Wolf tracks cross a patch of daylight.",
                goldfieldCave, $"{gullet.RoomKey}To{goldfieldCave.RoomKey}"));

            gullet.AddExit(new Exit(
                "Beneath the green bottles",
                "The plank road leads to a toll bridge over a deep cleft.",
                toll, $"{gullet.RoomKey}To{toll.RoomKey}"));
        }
    }
}
