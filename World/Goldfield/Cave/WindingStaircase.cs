using fire_ash_server.Enums;
using fire_ash_server.Moves;
using fire_ash_server.Props;
using fire_ash_server.Props.Items;

namespace fire_ash_server.World.Goldfield.Cave
{
    internal static class WindingStaircase
    {
        public static Room Create(Room loft)
        {
            Room stairs = new Room(RoomKey.WindingStaircase, "Winding Staircase",
                "A winding stone staircase follows the curved inner wall of a round tower. " +
                "Midway between floors, the steps widen into a small landing. " +
                "A narrow window offers a view of the cavern outside. A thick bell rope hangs down the open centre of the stairwell.");

            Item landing = new Item("Landing", "Midway between floors",
                "The landing is just wide enough for two people to pass. " +
                "A shallow groove runs along the inner edge where the bell rope has rubbed against the stone.",
                "windingStaircase.landing");
            stairs.AddItem(landing);

            Item rope = new Item("Bell Rope", "Within reach of the landing",
                "The hemp is worn smooth where it rubs against the stone. The rope runs straight up to the bell in the loft.",
                "windingStaircase.rope");
            rope.AddMove(new SkillCheck(MoveKey.climb.ToString(), "Climb the bell rope to the Bell Loft.",
                new SkillNumber(Skill.Athletics, 7), false,
                soul =>
                {
                    Room loft = Program.WorldSoul.GetRoom(RoomKey.BellLoft);
                    soul.Character.GoToRoom(loft, broadcast: true, onArrival: () =>
                        loft.BroadcastToSoulsInRoom($"{soul.Character.Name} pulls up over the edge of the stairwell."));
                    return Task.FromResult("");
                },
                soul =>
                {
                    Character player = soul.Character;
                    player.BroadcastToSoulsInRoom($"{player.Name} slips off the rope and falls back onto the landing.");
                    player.TakeDamage(new Damage(new Roll(new Die(1, 4), 0, RollType.Damage, null), DamageType.Bludgeoning), "the fall");
                    return Task.FromResult("");
                })
            {
                BeforeRollMessage = "starts climbing the bell rope.",
                Range = RangeType.CloseSingleTarget,
                IsMovement = true,
                AllowedInCombat = false,
                Repeatable = true
            });
            stairs.AddItem(rope);

            Item window = new Item("Narrow Window", "In the wall beside the landing",
                "Far below, the river runs past the roof of the waterworks. " +
                "Sheer walls of rock rise on either side of the tower. " +
                "High above, a handful of distant lights flicker through a gap in the stone.",
                "windingStaircase.window");
            stairs.AddItem(window);

            Exit exitToLoft = new Exit(
                "Above the landing",
                "The staircase winds up towards a wooden loft. The rim of a bronze bell catches the light high overhead.",
                loft, $"{stairs.RoomKey}To{loft.RoomKey}");
            stairs.AddExit(exitToLoft);

            stairs.CreateRespawningMonster(MonsterCreator.DrownedWheelman, 7, 16, 1, exitToLoft);

            return stairs;
        }

        public static void AddRemainingExits(Room stairs, Room sluice)
        {
            stairs.AddExit(new Exit(
                "Below the landing",
                "Stone steps spiral down the tower wall. Far below, the bell rope ends beside a doorway in the waterworks.",
                sluice, $"{stairs.RoomKey}To{sluice.RoomKey}"));
        }
    }
}
