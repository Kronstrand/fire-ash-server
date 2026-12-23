using fire_ash_server.Enums;
using fire_ash_server.Props;
using fire_ash_server.World.AI;
using static fire_ash_server.Helpers;

namespace fire_ash_server.World
{
    internal static class Behavior
    {
        public static Dictionary<BehaviorKey, Action<Character>> behaviors = new();
        public static Dictionary<BehaviorKey, Dictionary<Goal, GoalAction>> goalActionsByBehaviorKey = new();


        static public void InitBehavior()
        {
            behaviors.TryAdd(BehaviorKey.CaveWolf, UpdateCaveWolf);
            behaviors.TryAdd(BehaviorKey.InnBard, UpdateInnBard);
            InitWolfCafeGoalAction();
        }

        static private void InitWolfCafeGoalAction()
        {
            if (!goalActionsByBehaviorKey.ContainsKey(BehaviorKey.CaveWolf))
            {
                GoalAction caveWolfRest = new GoalAction((c) => c.AI_MoveToDarkSpot(), null, Goal.LeaveRoom, false);
                GoalAction caveWolfhuntPray = new GoalAction((c) => c.AI_Prey(), Goal.Rest, Goal.LeaveRoom, false);
                GoalAction caveWolfleaveRoom = new GoalAction((c) => c.AI_ExitRoom(), null, null, true);

                Dictionary<Goal, GoalAction> goalActions = new();
                goalActions.TryAdd(Goal.Rest, caveWolfRest);
                goalActions.TryAdd(Goal.HuntPrey, caveWolfhuntPray);
                goalActions.TryAdd(Goal.LeaveRoom, caveWolfleaveRoom);

                goalActionsByBehaviorKey.Add(BehaviorKey.CaveWolf, goalActions);
            }
        }
        static private void UpdateCaveWolf(Character character)
        {
            if (character.LastAte.AddMinutes(1) <= DateTime.UtcNow)
            {
                if (!character.Goals.Contains(Goal.HuntPrey))
                    character.Goals.Push(Goal.HuntPrey);

            }

            character.ExecuteAIGoalAndTryEnambleCombat();
        }

        static private void UpdateInnBard(Character character)
        {
            if (character.CurrentRoom.RoomKey != Description(RoomKey.GoldfieldInn))
                return;

            if (character.NextAmbientAction > DateTime.UtcNow)
                return;

            string[] moments =
            {
                "Felendrik taps a slow rhythm against his mug and sings a few lines about a field that remembers every hand that worked it.",
                "Felendrik hums an old road tune under his breath, pausing whenever the melody reaches a verse he cannot quite recall.",
                "Felendrik leans toward the hearth and offers the room a dry little song about a traveler who mistook a scarecrow for a magistrate.",
                "Felendrik listens to the inn for a while, then quietly plucks a wandering melody on his instrument."
            };

            character.CurrentRoom.BroadcastToSoulsInRoom(moments[Random.Shared.Next(moments.Length)]);
            character.LastAmbientAction = DateTime.UtcNow;
            character.NextAmbientAction = DateTime.UtcNow.AddMinutes(Random.Shared.Next(3, 9));
        }

    }
}
