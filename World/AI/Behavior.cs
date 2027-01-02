using fire_ash_server.Enums;
using fire_ash_server.Moves;
using fire_ash_server.Props;
using fire_ash_server.Props.Items;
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
            behaviors.TryAdd(BehaviorKey.GraveRat, UpdateGraveRat);
            behaviors.TryAdd(BehaviorKey.CaveWolf, UpdateCaveWolf);
            behaviors.TryAdd(BehaviorKey.InnBard, UpdateInnBard);
            behaviors.TryAdd(BehaviorKey.Innkeeper, UpdateInnkeeper);
            behaviors.TryAdd(BehaviorKey.KettleRunner, UpdateKettleRunner);
            behaviors.TryAdd(BehaviorKey.KettleGuard, UpdateKettleGuard);
            behaviors.TryAdd(BehaviorKey.ReturnToPost, UpdateReturnToPost);
            behaviors.TryAdd(BehaviorKey.TempleCaretaker, UpdateTempleCaretaker);
            goalActionsByBehaviorKey.TryAdd(BehaviorKey.KettleRunner, new Dictionary<Goal, GoalAction>
            {
                [Goal.GatherGoldberries] = new GoalAction(GatherGoldberries, Goal.DeliverGoldberries, null, false),
                [Goal.DeliverGoldberries] = new GoalAction(DeliverGoldberries, null, null, false)
            });
            InitWolfCafeGoalAction();
        }

        private static void UpdateReturnToPost(Character npc)
        {
            if (npc.Dead || npc.InCombat || npc.PostRoomKey == null ||
                DateTime.UtcNow < npc.NextAmbientAction || npc.CanSpeakHere())
                return;

            if (npc.SpeakingTo != null)
                npc.DialogueManager?.EndSpeakWith();
            if (npc.TradingWith != null || npc.HasCondition(Condition.Stunned) || npc.HasCondition(Condition.Rooted))
                return;

            npc.NextAmbientAction = DateTime.UtcNow.AddSeconds(2);
            Room home = Program.WorldSoul.GetRoom(npc.PostRoomKey);
            if (npc.CurrentRoom != home)
                npc.AI_TravelTo(home);
            else if (home.GetPropsInRoom().FirstOrDefault(p => p.Id == npc.PostPropId) is Prop post)
                _ = new MoveTo(npc.Soul, post).Execute(npc.Soul);
        }

        private static void UpdateTempleCaretaker(Character caretaker)
        {
            if (caretaker.Dead || caretaker.InCombat || caretaker.SpeakingTo != null ||
                caretaker.TradingWith != null || caretaker.HasCondition(Condition.Stunned) ||
                caretaker.HasCondition(Condition.Rooted) || DateTime.UtcNow < caretaker.NextAmbientAction)
                return;

            Room room = caretaker.CurrentRoom;
            bool atPost = caretaker.CanSpeakHere();
            Coins? coins;
            if (atPost)
            {
                if (DateTime.UtcNow < caretaker.LastAmbientAction.AddSeconds(15))
                    return;
                caretaker.LastAmbientAction = DateTime.UtcNow;
                coins = room.Items.OfType<Coins>().FirstOrDefault(c => !c.IsHidden());
                if (coins == null)
                    return;

                if (caretaker.IsInGroupWith(coins) != true)
                {
                    caretaker.NextAmbientAction = DateTime.UtcNow.AddSeconds(2);
                    _ = new MoveTo(caretaker.Soul, coins).Execute(caretaker.Soul);
                    caretaker.TryEnableCombat();
                    return;
                }
            }
            else
            {
                coins = caretaker.LookAt as Coins;
                if (room.RoomKey != caretaker.PostRoomKey || coins == null ||
                    !room.Items.Contains(coins) || caretaker.IsInGroupWith(coins) != true)
                {
                    UpdateReturnToPost(caretaker);
                    return;
                }
            }

            caretaker.NextAmbientAction = DateTime.UtcNow.AddSeconds(2);
            lock (Character.TradeLock)
            {
                if (!room.Items.Contains(coins) || coins.IsHidden())
                    return;
                _ = new Grab(caretaker.Soul, coins).Execute(caretaker.Soul);
                if (!room.Items.Contains(coins))
                    caretaker.Speak("Ah, a gift from Lorath!");
            }
            caretaker.TryEnableCombat();
        }

        private static void UpdateKettleGuard(Character guard)
        {
            if (!guard.Faction.KeyIs(FactionKey.KettleKeepers) || guard.Dead || guard.InCombat || guard.SpeakingTo != null ||
                guard.HasCondition(Condition.Stunned) || guard.HasCondition(Condition.Rooted) ||
                DateTime.UtcNow < guard.NextAmbientAction)
                return;

            guard.NextAmbientAction = DateTime.UtcNow.AddSeconds(2);
            Room shallows = Program.WorldSoul.GetRoom(RoomKey.Shallows);
            Room steading = Program.WorldSoul.GetRoom(RoomKey.RotBlightSteading);
            Exit entrance = shallows.Exits.First(e => e.GoToRoom == steading);

            Character? leader = guard.FindLeader();
            if (guard.LeaderId == null && guard.CurrentRoom == shallows)
                leader = shallows.Characters.FirstOrDefault(c =>
                    c.BehaviorKey == BehaviorKey.KettleRunner && c.Faction == guard.Faction && !c.Dead &&
                    c.Goals.TryPeek(out var goal) && goal == Goal.GatherGoldberries);

            if (leader == null || leader.Dead || leader.CurrentRoom == steading ||
                (leader.CurrentRoom == shallows && leader.IsInGroupWith(entrance) == true &&
                 leader.Goals.TryPeek(out var currentGoal) && currentGoal == Goal.DeliverGoldberries))
            {
                guard.LeaderId = null;
                if (guard.CurrentRoom != shallows)
                    guard.AI_TravelTo(shallows);
                else if (guard.IsInGroupWith(entrance) != true)
                    _ = new MoveTo(guard.Soul, entrance).Execute(guard.Soul);
            }
            else
            {
                guard.LeaderId = leader.Id;
                guard.AI_Follow(leader, moveToLeader: true);
            }

            guard.TryEnableCombat();
        }

        private static void UpdateKettleRunner(Character runner)
        {
            if (runner.Dead || runner.InCombat || runner.SpeakingTo != null ||
                runner.HasCondition(Condition.Stunned) || runner.HasCondition(Condition.Rooted) ||
                DateTime.UtcNow < runner.NextAmbientAction)
                return;

            if (!runner.Goals.Any())
                runner.Goals.Push(Goal.GatherGoldberries);

            // A room change can put the runner in another room's update during this same tick.
            runner.NextAmbientAction = DateTime.UtcNow.AddSeconds(4);
            runner.ExecuteAIGoalAndTryEnambleCombat();
        }

        private static readonly Action<Character>[] BerryPickingReactions =
        {
            c => c.Speak("That's a good one. Shame what's going to happen to it."),
            c => c.Speak("Ingredient acquisition. Getting quite good at saying that."),
            c => c.Speak("One day I'll be the one holding the paddle."),
            c => c.BroadcastToSoulsInRoom($"{c.Name} rubs a yellow stain on his thumb and manages to stain two more fingers."),
            c => c.BroadcastToSoulsInRoom($"{c.Name} fishes a leaf out of his basket and tucks it back into the bush."),
            c => c.BroadcastToSoulsInRoom($"{c.Name} counts on his fingers, frowns and starts again."),
            c => c.BroadcastToSoulsInRoom($"{c.Name} gives the bush a little pat."),
            c => c.BroadcastToSoulsInRoom($"{c.Name} checks the stitching on the bottom of his basket with a fingertip. It pokes through."),
            c => c.BroadcastToSoulsInRoom($"{c.Name} works a tiny thorn out of his thumb with his teeth."),
            c => c.BroadcastToSoulsInRoom($"{c.Name} starts to whistle, then glances about and settles for humming."),
            c => c.BroadcastToSoulsInRoom($"{c.Name} twists round to peer into his basket. The basket turns with him.")
        };

        private static BehaviorResult GatherGoldberries(Character runner)
        {
            int carried = runner.Inventory.Items.Count(i => i.Name == Names.Goldberry);
            if (carried >= 3)
                return BehaviorResult.Completed;

            Room farm = Program.WorldSoul.GetRoom(RoomKey.GoldfieldFarmland);
            if (runner.CurrentRoom != farm)
                return runner.AI_TravelTo(farm);

            var bush = farm.GetItemById(Ids.GoldberryBush);
            if (bush == null)
                return BehaviorResult.Completed;

            if (runner.IsInGroupWith(bush) != true)
            {
                _ = new MoveTo(runner.Soul, bush).Execute(runner.Soul);
                runner.NextAmbientAction = DateTime.UtcNow.AddSeconds(15);
                return BehaviorResult.Inprogress;
            }

            var berry = bush.Items.FirstOrDefault(i => i.Name == Names.Goldberry);
            if (berry == null)
            {
                if (carried == 0)
                    runner.BroadcastToSoulsInRoom($"{runner.Name} parts the branches, checks the empty basket and sighs. \"Greedy humans.\"");
                return BehaviorResult.Completed;
            }

            _ = new Grab(runner.Soul, berry).Execute(runner.Soul);
            if (berry.HeldBy == runner.Inventory)
                BerryPickingReactions[Random.Shared.Next(BerryPickingReactions.Length)](runner);

            if (carried + 1 < 3 && bush.Items.Any(i => i.Name == Names.Goldberry))
                runner.NextAmbientAction = DateTime.UtcNow.AddSeconds(8);
            return BehaviorResult.Inprogress;
        }

        private static BehaviorResult DeliverGoldberries(Character runner)
        {
            Room home = Program.WorldSoul.GetRoom(RoomKey.RotBlightSteading);
            if (runner.CurrentRoom != home)
                return runner.AI_TravelTo(home);

            var vats = home.GetItemById(Ids.ClayVats);
            if (vats == null)
            {
                runner.NextAmbientAction = DateTime.UtcNow.AddMinutes(1);
                return BehaviorResult.CantComplete;
            }
            if (runner.IsInGroupWith(vats) != true)
            {
                _ = new MoveTo(runner.Soul, vats).Execute(runner.Soul);
                return BehaviorResult.Inprogress;
            }

            var berries = runner.Inventory.Items.Where(i => i.Name == Names.Goldberry).Take(3).ToList();
            if (berries.Count == 0)
                runner.BroadcastToSoulsInRoom($"{runner.Name} peers into the empty basket and mutters, \"I checked twice.\"");
            else
            {
                string amount = berries.Count == 1 ? "one Goldberry" : $"{NumberToWord(berries.Count).ToLowerInvariant()} Goldberries";
                runner.BroadcastToSoulsInRoom($"{runner.Name} tips {amount} into a simmering clay vat and gives the basket a final shake.");
                foreach (var berry in berries)
                    runner.DestroyHeldItem(berry);
            }
            runner.NextAmbientAction = DateTime.UtcNow.AddMinutes(Random.Shared.Next(12, 19));
            return BehaviorResult.Completed;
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
        private static void UpdateGraveRat(Character rat)
        {
            if (rat.Dead || rat.InCombat || rat.HasCondition(Condition.Stunned) ||
                rat.HasCondition(Condition.Rooted) || DateTime.UtcNow < rat.NextAmbientAction)
                return;

            rat.NextAmbientAction = DateTime.UtcNow.AddSeconds(3);
            var bait = rat.CurrentRoom.Items.FirstOrDefault(i => i.Name == Names.PoisonedGoldberry && !i.IsHidden());
            if (bait != null)
            {
                if (rat.IsInGroupWith(bait) != true)
                {
                    _ = new MoveTo(rat.Soul, bait).Execute(rat.Soul);
                    rat.TryEnableCombat();
                }
                else if (rat.CurrentRoom.Items.Remove(bait))
                {
                    bait.RemoveFromCurrentGrouping();
                    bait.HeldBy = null;
                    rat.BroadcastToSoulsInRoom($"{rat.Name} gulps down the poisoned goldberry. Its legs stiffen and it topples over, silent.");
                    var stiffRat = ConsumableList.StiffGraveRat();
                    rat.CurrentRoom.AddItem(stiffRat);
                    stiffRat.MoveToGroup(rat);
                    // The scream stays in the body until impact. Skip the normal death event.
                    rat.Dead = true;
                    rat.ConsumeCorpse(consumeMeat: true);
                }
                return;
            }

            var world = Program.WorldSoul;
            Room destination = world.GetRoom(RoomKey.GoldfieldGraveyard);
            var bush = destination.GetItemById(Ids.GraveyardGoldberryBush);
            if (bush == null || !bush.Items.Any(i => i.Name == Names.Goldberry))
            {
                destination = world.GetRoom(RoomKey.GoldfieldFarmland);
                bush = destination.GetItemById(Ids.GoldberryBush);
            }

            var berry = bush?.Items.FirstOrDefault(i => i.Name == Names.Goldberry);
            if (rat.LastAte.AddMinutes(5) > DateTime.UtcNow || bush == null || berry == null)
            {
                if (rat.AI_MoveToDarkSpot(preferAwayFromExits: true) == BehaviorResult.CantComplete)
                    rat.AI_TravelTo(world.GetRoom(RoomKey.GoldfieldMausoleum));
            }
            else if (rat.CurrentRoom != destination)
                rat.AI_TravelTo(destination);
            else if (rat.IsInGroupWith(bush) != true)
            {
                _ = new MoveTo(rat.Soul, bush).Execute(rat.Soul);
                rat.NextAmbientAction = DateTime.UtcNow.AddSeconds(8);
            }
            else if (bush.Items.Remove(berry))
            {
                berry.HeldBy = null;
                rat.LastAte = DateTime.UtcNow;
                rat.BroadcastToSoulsInRoom($"{rat.Name} nips a goldberry off the bush and gobbles it up.");
            }
            rat.TryEnableCombat();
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

        public static bool CanBakePie(Character mira)
        {
            return mira.Inventory.Items.Count(i => i.Name == Description(ItemFactoryKey.GoldBerryPie)) < 2 &&
                   mira.Inventory.Items.Count(i => i.Name == Names.Goldberry) >= 3;
        }

        private static void UpdateInnkeeper(Character mira)
        {
            if (mira.Dead || mira.InCombat || mira.NextAmbientAction > DateTime.UtcNow ||
                mira.SpeakingTo != null || mira.TradingWith != null ||
                mira.CurrentRoom.Characters.Any(c => c.TradingWith == mira))
                return;

            lock (Character.TradeLock)
            {
                mira.NextAmbientAction = DateTime.UtcNow.AddMinutes(Random.Shared.Next(1, 3));
                if (!CanBakePie(mira))
                    return;

                foreach (var berry in mira.Inventory.Items.Where(i => i.Name == Names.Goldberry).Take(3).ToList())
                {
                    mira.DestroyHeldItem(berry);
                    berry.HeldBy = null;
                }
                mira.AddToInventory(ItemFactory.Registry[ItemFactoryKey.GoldBerryPie]());
            }

            mira.BroadcastToSoulsInRoom($"{mira.Name} draws a goldberry pie from the oven. " +
                "A bead of golden juice bubbles through a crack in the crust.");
            FelendrikSmellsPie(mira);
        }

        private static void FelendrikSmellsPie(Character mira)
        {
            Room room = mira.CurrentRoom;
            Character? bard = room.Characters.FirstOrDefault(c => c.BehaviorKey == BehaviorKey.InnBard && c.Soul.IsDaemon);
            if (bard == null || bard.Dead || bard.IsHidden() || bard.InCombat || bard.HasCondition(Condition.Stunned) ||
                bard.SpeakingTo != null || bard.TradingWith != null || room.Characters.Any(c => c.TradingWith == bard))
                return;

            string moment = $"{bard.Name} lifts his head and sniffs the air as the smell of baking goldberries fills the room.";
            if (Random.Shared.Next(100) < 15)
            {
                moment += "\nHe sings, \"A slice for the weary, a slice for the thin,\n" +
                    "A slice for the bard with a tune for the inn.\n" +
                    $"Now, {mira.Name}, before you divide it in three,\n" +
                    "The weary, the thin and the bard are all me.\"";
                bard.LastAmbientAction = DateTime.UtcNow;
                if (bard.LeaderId == null)
                    bard.NextAmbientAction = DateTime.UtcNow.AddMinutes(Random.Shared.Next(3, 9));
            }
            room.BroadcastToSoulsInRoom(moment);
        }

        static private void UpdateInnBard(Character character)
        {
            if (character.Dead || character.InCombat || character.SpeakingTo != null ||
                character.TradingWith != null || character.HasCondition(Condition.Stunned) ||
                character.HasCondition(Condition.Rooted) || character.NextAmbientAction > DateTime.UtcNow)
                return;

            if (character.CurrentRoom.Characters.Any(c => c.TradingWith == character))
                return;

            Room inn = Program.WorldSoul.GetRoom(RoomKey.GoldfieldInn);
            if (character.LeaderId != null || character.CurrentRoom != inn)
            {
                character.NextAmbientAction = DateTime.UtcNow.AddSeconds(2);
                Character? leader = character.FindLeader();
                if (leader != null && !leader.Dead && leader.Faction == character.Faction)
                    character.AI_Follow(leader, moveToLeader: false);
                else
                {
                    character.LeaveParty();
                    character.AI_TravelTo(inn);
                }
                character.TryEnableCombat();
                return;
            }

            var counter = inn.GetItemById(Ids.InnCounter);
            if (counter != null && character.IsInGroupWith(counter) != true)
            {
                character.NextAmbientAction = DateTime.UtcNow.AddSeconds(2);
                _ = new MoveTo(character.Soul, counter).Execute(character.Soul);
                character.TryEnableCombat();
                return;
            }

            const string berrySong = "Felendrik sings with a perfectly straight face,\n" +
                "\"Grib picked the berries, Nob stood guard,\n" +
                "They stripped the bushes in the yard.\n" +
                "So if they took the whole supply,\n" +
                $"What did {Names.Mira} put in the pie?\"";

            List<string> moments = new()
            {
                berrySong,
                "Felendrik taps a slow rhythm against his mug and sings a few lines about a field that remembers every hand that worked it.",
                "Felendrik hums an old road tune under his breath, pausing whenever the melody reaches a verse he cannot quite recall.",
                "Felendrik leans toward the hearth and offers the room a dry little song about a traveler who mistook a scarecrow for a magistrate.",
                "Felendrik listens to the inn for a while, then quietly plucks a wandering melody on his instrument."
            };

            var endings = FelendrikDialogue.BalladEndings.Where(ending => inn.Characters.Any(listener =>
                !listener.Dead && listener.HasFlag(ending.Key, character.Id))).ToList();
            if (endings.Count > 0)
            {
                string verse = endings[Random.Shared.Next(endings.Count)].Value;
                moments.Add($"{character.Name} sings the ballad of the brothers at the ford.\n" +
                    $"\"{FelendrikDialogue.BalladOpening}\n\n{verse}\"");
            }

            string moment = moments[Random.Shared.Next(moments.Count)];
            character.CurrentRoom.BroadcastToSoulsInRoom(moment);
            if (moment == berrySong)
            {
                Character? mira = character.CurrentRoom.Characters.FirstOrDefault(c =>
                    c.NPC && c.Name == Names.Mira && !c.Dead && c.Soul.IsDaemon);
                mira?.Speak("Whatever's in it, Felendrik, you've had three slices.");
            }
            character.LastAmbientAction = DateTime.UtcNow;
            character.NextAmbientAction = DateTime.UtcNow.AddMinutes(Random.Shared.Next(3, 9));
        }

    }
}
