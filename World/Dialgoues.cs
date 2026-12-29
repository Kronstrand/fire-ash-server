using System;
using fire_ash_server.Abstract_Entities;
using fire_ash_server.Dialogue;
using fire_ash_server.Enums;
using fire_ash_server.Props;
using fire_ash_server.Props.Items;
using fire_ash_server.Props.Items.Weapons;
using fire_ash_server.World.BioMechWorld.Temple;
using fire_ash_server.World.Goldfield;
using static fire_ash_server.World.ConsumableList;

namespace fire_ash_server.World
{
    static class Dialogues
    {
        public static Dictionary<DialogueKey, Func<DialogueNode>> Registry = new Dictionary<DialogueKey, Func<DialogueNode>>();

        public static void InitDicts()
        {
            Registry.Add(DialogueKey.CaretakerTempleOfLorath, CaretakerTempleOfLorath);
            Registry.Add(DialogueKey.RotMinder, RotMinder);
            Registry.Add(DialogueKey.Shaman, Shaman);
            Registry.Add(DialogueKey.MarrowMiller, MarrowMiller);
            Registry.Add(DialogueKey.KettleRunner, KettleRunner);
            Registry.Add(DialogueKey.InnBard, InnBard);
            Registry.Add(DialogueKey.GoldfieldGuard, GoldfieldGuard);
            Registry.Add(DialogueKey.Innkeeper, Innkeeper);
            Registry.Add(DialogueKey.BridgeTrader, BridgeTrader);
        }

        private static DialogueNode BridgeTrader()
        {
            DialogueNode greeting = new DialogueNode(
                "Pell. Trader, author, and for three very unpleasant weeks, a footnote in the Goldfield burial register.");
            greeting.AddChoice("What did you write?", new DialogueNode(
                "The Art of Throwing Grave Rats. First proper study of the grave rat as a throwing weapon. " +
                "I did all the drawings myself. Even the view from the receiving end."));
            greeting.AddChoice("How did you get out of the burial register?", new DialogueNode(
                "Had to go down there in person. Twice. First time they said I was upsetting the widow."));
            greeting.AddChoice("I'll have a look at your wares.", new DialogueNode(
                "Take your time. I've got hours. According to the clerk, they're all borrowed."));
            return greeting;
        }

        private static DialogueNode Innkeeper()
        {
            DialogueNode greeting = new DialogueNode(
                "If you're heading out to the fields, I'll buy any goldberries you bring back. " +
                "Takes three for a pie. Four if I let Felendrik near the kitchen.");
            greeting.AddChoice("Where do they grow?", new DialogueNode(
                "Take the dirt path from Goldfield Square to the farmland. Look for a twisted bush " +
                "near the edge of the fields. Pick the wrinkled ones. They're the sweetest."));
            greeting.AddChoice("What if I find fewer than three?", new DialogueNode(
                "I'll buy them one at a time. Sell me what you've got and I'll put them aside till I have enough."));
            greeting.OnAfterEvent = dm =>
            {
                Character player = dm.Initiater!;
                Character mira = dm.SpeakingCharacter;
                if (mira.GetPersonalRelationship(player) < 1 || player.HasFlag(FlagKey.LearnedAboutGraveRatPie, mira.Id))
                    return;

                mira.BroadcastToSoulsInRoom($"{mira.Name} glances towards the door and leans in.");
                _ = player.Soul.SendAsync(
                    "Mira whispers, \"There's another pie I make. Reckon I can trust you to keep quiet about it. " +
                    "Gran always said grave rats spend so much time among the dead, they learn to keep the voices out. " +
                    "Tie a knot in the crust and for an hour after you eat it, you can too. " +
                    "Old witchcraft. They ran Gran out of two villages for it.\n\n" +
                    "Bring me one portion of grave rat meat and I'll bake you one. " +
                    "And if anyone asks, you had the goldberry.\"");
                player.AddFlag(new Flag(FlagKey.LearnedAboutGraveRatPie, mira.Id));
            };
            greeting.AddChoice(new DialogueChoice("Quietly ask for a grave rat pie.", dm =>
            {
                Character player = dm.Initiater!;
                Item? meat = player.Inventory.Items.FirstOrDefault(i => i.Name == Names.GraveRatMeat);
                if (meat == null)
                    return new DialogueNode("")
                    {
                        OnAfterEvent = d => _ = d.Initiater!.Soul.SendAsync(
                            "Mira whispers, \"I'll need one portion of grave rat meat. Keep it wrapped, mind.\"")
                    };

                player.LookBackFromItem(meat);
                player.DestroyHeldItem(meat);
                player.AddToInventory(GraveRatPie());
                return new DialogueNode(d => $"{d.SpeakingCharacter.Name} disappears into the kitchen. " +
                    $"A little while later she slips {player.Name} a warm parcel wrapped in brown paper.");
            }, dm => dm.SpeakingCharacter.GetPersonalRelationship(dm.Initiater!) >= 1 &&
                     dm.Initiater!.HasFlag(FlagKey.LearnedAboutGraveRatPie, dm.SpeakingCharacter.Id)));
            greeting.AddChoice("I'll keep an eye out.", new DialogueNode(
                "Much obliged. And if you see a goblin with a basket, pick faster."));
            return greeting;
        }

        private static DialogueNode GoldfieldGuard()
        {
            DialogueNode greeting = new DialogueNode(
                "I keep spare blades for anyone willing to defend Goldfield. Need one, or have you got one to spare?");

            greeting.AddChoice("Could I have a sword?", dm =>
            {
                Character player = dm.Initiater!;
                Character guard = dm.SpeakingCharacter;
                if (player.HasFlag(FlagKey.ReceivedGuardSword, guard.Id))
                    return new DialogueNode("You've had your blade. Leave the next one for someone else.");

                Sword? sword = guard.Inventory.Items.OfType<Sword>().FirstOrDefault();
                if (sword == null)
                    return new DialogueNode("I'm down to my own blade. Try me again when someone's brought in a spare.");

                player.AddToInventory(sword);
                player.AddFlag(new Flag(FlagKey.ReceivedGuardSword, guard.Id));
                return new DialogueNode(_ =>
                    $"{guard.Name} hands {player.Name} a {sword.Name}.\n" +
                    "\"If the wolves make it past me, you're next in line. Keep it handy.\"");
            });

            greeting.AddChoice("I'd like to donate a sword to the town guard.", dm =>
            {
                Character player = dm.Initiater!;
                Character guard = dm.SpeakingCharacter;
                var swords = player.Inventory.Items.OfType<Sword>().DistinctBy(s => s.Name).ToList();
                if (swords.Count == 0)
                    return new DialogueNode("Doesn't look like you've got a spare. Keep what you're using.");

                DialogueNode offer = new DialogueNode("Which blade can you spare?");
                foreach (Sword sword in swords)
                {
                    offer.AddChoice($"Donate {sword.Name}.", _ =>
                    {
                        if (!player.Inventory.Items.Contains(sword))
                            return new DialogueNode("I don't see that one in your pack.");

                        guard.AddToInventory(sword);
                        player.LookBackFromItem(sword);

                        int donations = player.IncrementFlagCount(FlagKey.DonatedGuardSwords, guard.Id);
                        int received = player.HasFlag(FlagKey.ReceivedGuardSword, guard.Id) ? 1 : 0;
                        int contribution = donations - received;
                        bool earnedReputation = contribution >= 2 && !player.HasFlag(FlagKey.GuardSwordReward, guard.Id);
                        string reply = earnedReputation
                            ? "That's two more blades for the watch. I'll make sure Goldfield knows who to thank."
                            : "Thank you. That's one less soul facing a wolf with a pitchfork.";
                        DialogueNode response = new DialogueNode(_ =>
                            $"{guard.Name} takes the {sword.Name} from {player.Name}.\n\"{reply}\"");
                        if (contribution == 1 && !player.HasFlag(FlagKey.GuardSwordApproval, guard.Id))
                        {
                            response.OnAfterEvent = _ =>
                            {
                                player.AddFlag(new Flag(FlagKey.GuardSwordApproval, guard.Id));
                                guard.ModifyPersonalRelationshipAndBroadcast(player, 1);
                            };
                        }
                        else if (earnedReputation)
                        {
                            response.OnAfterEvent = dialogue =>
                            {
                                player.AddFlag(new Flag(FlagKey.GuardSwordReward, guard.Id));
                                dialogue.ImproveRelationship();
                            };
                        }
                        return response;
                    });
                }
                offer.AddChoice("I've changed my mind.", new DialogueNode("Fair enough. Keep it sharp."));
                return offer;
            });
            greeting.AddChoice("Neither. Just passing through.", new DialogueNode("Watch the road by the fields."));
            return greeting;
        }

        internal const string BalladOpening =
            "I found my brother by the ford,\nHis back was turned to me.\n" +
            "I drew the knife our father wore\nAnd counted up to three.";

        internal static readonly Dictionary<FlagKey, string> BalladEndings = new()
        {
            [FlagKey.BalladRing] = "He'd sold our mother's wedding ring.\nI asked him for my share.\n" +
                "He pointed to her new headstone.\n'Your half is over there.'",
            [FlagKey.BalladMercy] = "I counted four, I counted five,\nThen called him by his name.\n" +
                "He turned and showed me his own knife,\nAnd wept for very shame.",
            [FlagKey.BalladMurder] = "I lied about the count of three.\nI struck him on the one.\n" +
                "Our father buried both his boys\nBefore the week was done.",
            [FlagKey.BalladDelay] = "I stood so long deciding there,\nMy knife began to rust.\n" +
                "My brother died of sheer old age\nAnd saved me all the fuss."
        };

        private const int FelendrikConfrontationThreshold = -2;
        private const int FelendrikDepartureThreshold = -5;

        private static DialogueNode InnBard()
        {
            DialogueNode greeting = new DialogueNode(dm =>
                $"{dm.SpeakingCharacter.Name} sings in a low, steady voice.\n\"{BalladOpening}\"\n" +
                $"He stills the strings with his palm and looks straight at {dm.Initiater!.Name}.\n" +
                "\"Well? Would you have killed him?\"");

            DialogueNode invitation = new DialogueNode(
                "Four months I've spent on that verse. Then you come along. " +
                "I'm Felendrik, by the way. I think I could write something worth singing if I spent a little time on the road. " +
                "Would you mind some company?");
            DialogueNode past = new DialogueNode(
                "I used to have someone to try a verse out on. We could finish a song between breakfast and the next village.");
            DialogueNode deflection = new DialogueNode(dm =>
                $"{dm.SpeakingCharacter.Name} says: \"Oh, you know. People change. Roads fork. All that.\"\n" +
                "He gives the strings a lazy strum.\n" +
                "\"Anyway. How do you feel about travelling with a bard?\"");
            past.AddChoice("What happened?", deflection);
            past.AddChoice("Maybe you need to get back on the road.", invitation);

            DialogueNode dramaticPause = new DialogueNode(
                "It's called a dramatic pause. I was rather enjoying it. Now, would you have killed him?");

            DialogueNode Ending(FlagKey ending, string reply, int approval)
            {
                DialogueNode verse = new DialogueNode(dm =>
                    $"{dm.SpeakingCharacter.Name} says: \"{reply}\"\nHe picks up the tune again.\n\"{BalladEndings[ending]}\"");
                verse.OnAfterEvent = dm =>
                {
                    dm.Initiater!.AddFlag(new Flag(ending, dm.SpeakingCharacter.Id));
                    Character? mira = dm.SpeakingCharacter.CurrentRoom.Characters.FirstOrDefault(c =>
                        c.Name == Names.Mira && !c.Dead && c.Soul.IsDaemon);
                    mira?.ModifyPersonalRelationshipAndBroadcast(dm.Initiater, approval);
                };
                verse.AddChoice("Do you always ask strangers to finish your songs?", past);
                verse.AddChoice("How long have you been working on that?", invitation);
                return verse;
            }

            greeting.AddChoice("Depends. What did his brother do?", Ending(FlagKey.BalladRing, "You'd have asked him. That changes things.", 1));
            greeting.AddChoice("No. Blood is blood.", Ending(FlagKey.BalladMercy, "A long count, then.", 1));
            greeting.AddChoice("I'd have killed him sooner.", Ending(FlagKey.BalladMurder, "Well, that saves me a line.", -1));
            foreach (var choice in greeting.Choices)
                dramaticPause.AddChoice(choice);
            DialogueNode caught = Ending(FlagKey.BalladDelay, "I was hoping you'd be too caught up in the murder to notice.", 1);
            bool InsightCheck(DialogueManager dm)
            {
                Character player = dm.Initiater!;
                Roll roll = new Roll(player.GetModifer(Skill.Insight), RollType.SkillCheck, player);
                bool success = roll.GetSum() >= dm.SpeakingCharacter.GetPassiveDC(Skill.Deception);
                _ = player.Soul.SendAsync($"You rolled {roll} on your Insight check and {(success ? "succeeded" : "failed")}.");
                return success;
            }

            DialogueNode insight = new DialogueNode("");
            insight.OnBeforeEvent = dm => dm.CurrentNode = InsightCheck(dm) ? caught : dramaticPause;
            greeting.AddChoice("You haven't finished writing it, have you? (Insight)", insight);

            DialogueNode unfinished = new DialogueNode("Changed your mind about helping me finish that song?");
            DialogueNode problem = new DialogueNode(
                "A man finds his brother by a ford, draws a knife and counts to three. " +
                "I've got a dozen rhymes for three and no idea what he does next. Would you have killed him?");
            foreach (var choice in dramaticPause.Choices)
                problem.AddChoice(choice);
            unfinished.AddChoice("Remind me how it goes.", greeting);
            unfinished.AddChoice("What seems to be the problem?", problem);
            unfinished.AddChoice("Maybe another time.", new DialogueNode("Take your time. He's still on three."));

            DialogueNode returning = new DialogueNode("Good to see you again. Care to come looking for a new song with me?");
            DialogueNode reunion = new DialogueNode("I missed the quiet when we parted. Then I missed the company. Shall we go again?");
            DialogueNode refusal = new DialogueNode(
                "I think we've established that we have rather different ideas of what constitutes an adventure.");
            DialogueNode join = new DialogueNode(
                "All right. If I start humming the same four notes over and over, say something. I can lose a day that way.");
            join.OnAfterEvent = dm =>
            {
                Character player = dm.Initiater!;
                dm.SpeakingCharacter.JoinParty(player);
                player.AddFlag(new Flag(FlagKey.Recruited, dm.SpeakingCharacter.Id));
                dm.SpeakingCharacter.NextAmbientAction = DateTime.UtcNow;
            };
            DialogueNode reflection = new DialogueNode("");
            DialogueNode admission = new DialogueNode(dm =>
                $"{dm.SpeakingCharacter.Name}'s fingers come to rest on the strings.\n" +
                "For a moment, he seems to consider the question.\n\"Me, I suppose.\"\n" +
                "He looks down at his instrument.\n\"Now, about that journey...\"");
            DialogueNode shrug = new DialogueNode(dm =>
                $"{dm.SpeakingCharacter.Name} says: \"Both, I imagine. That's usually how it goes.\"\n" +
                "He gives a small shrug.\n\"Now, about that journey...\"");
            reflection.OnBeforeEvent = dm => dm.CurrentNode = InsightCheck(dm) ? admission : shrug;
            deflection.AddChoice("Was it them or you who changed? (Insight)", reflection);
            foreach (var offer in new[] { invitation, deflection, admission, shrug, returning, reunion })
            {
                offer.AddChoice("Come with me. You might find a song along the way.",
                    dm => dm.SpeakingCharacter.GetPersonalRelationship(dm.Initiater!) <= FelendrikConfrontationThreshold ? refusal : join);
                offer.AddChoice("I'll be travelling alone for now.", new DialogueNode("Safe travels, then. Mind you remember the good bits."));
            }

            DialogueNode travelling = new DialogueNode("I was enjoying the quiet. What is it?");
            travelling.AddChoice("How's the song coming along?", new DialogueNode(
                "I've got the last line. I always get the last line."));
            travelling.AddChoice("I'll let you think.", new DialogueNode("Much obliged."));
            travelling.AddChoice("We should part ways here.", FelendrikLeaves(
                "I'll head back to the Golden Hearth Inn. Come by sometime. You might hear yourself in a verse."));
            DialogueNode entry = new DialogueNode("");
            entry.OnBeforeEvent = dm =>
            {
                if (dm.SpeakingCharacter.LeaderId != null)
                    dm.CurrentNode = dm.SpeakingCharacter.LeaderId == dm.Initiater!.Id
                        ? travelling : new DialogueNode("I've promised someone my company. Poor soul.");
                else if (dm.SpeakingCharacter.GetPersonalRelationship(dm.Initiater!) <= FelendrikConfrontationThreshold)
                    dm.CurrentNode = refusal;
                else if (dm.Initiater!.HasFlag(FlagKey.Recruited, dm.SpeakingCharacter.Id))
                    dm.CurrentNode = reunion;
                else if (dm.Initiater.HasFlag(FlagKey.CompletedIntroduction, dm.SpeakingCharacter.Id))
                    dm.CurrentNode = BalladEndings.Keys.Any(key => dm.Initiater.HasFlag(key, dm.SpeakingCharacter.Id))
                        ? returning : unfinished;
                else
                {
                    DialogueNode ignored = new DialogueNode(d =>
                        $"{d.SpeakingCharacter.Name} lets the silence stretch a moment, then quietly counts to four.");
                    ignored.OnAfterEvent = d => d.SpeakingCharacter.ModifyPersonalRelationshipAndBroadcast(d.Initiater!, -1);
                    greeting.AddChoice("Ignore him.", ignored);
                    dm.CurrentNode = greeting;
                }
            };
            return entry;
        }

        public static DialogueNode? FelendrikAfterCombat(Character bard, Character player)
        {
            int approval = bard.GetPersonalRelationship(player);
            int departureThreshold = FelendrikDepartureThreshold;
            if (player.HasFlag(FlagKey.IntimidatedCompanion, bard.Id))
                departureThreshold--;

            if (approval <= departureThreshold)
                return FelendrikLeaves("I told myself I'd speak up the next time I knew something was wrong. " +
                    "Took me long enough. I'm going back to the Golden Hearth Inn.");

            if (approval <= FelendrikConfrontationThreshold && !player.HasFlag(FlagKey.CompanionConfrontation, bard.Id))
            {
                player.AddFlag(new Flag(FlagKey.CompanionConfrontation, bard.Id));
                return FelendrikConfrontation(bard);
            }

            if (player.HasFlag(FlagKey.FirstCombatTogether, bard.Id))
                return null;

            player.AddFlag(new Flag(FlagKey.FirstCombatTogether, bard.Id));
            return FelendrikMemory();
        }

        private static DialogueNode FelendrikLeaves(string reply)
        {
            return new DialogueNode(reply)
            {
                OnAfterEvent = dm =>
                {
                    dm.SpeakingCharacter.LeaveParty();
                    dm.SpeakingCharacter.NextAmbientAction = DateTime.UtcNow;
                }
            };
        }

        private static DialogueNode FelendrikConfrontation(Character bard)
        {
            string pause = bard.EquippedItems.TryGetValue(InventorySlot.MainHand, out Item? weapon)
                ? $"{bard.Name} takes a moment to wipe his {weapon.Name.ToLowerInvariant()} clean."
                : $"{bard.Name} rubs his hands on his trousers, then looks up.";
            DialogueNode confrontation = new DialogueNode(dm =>
                $"{pause}\n\"When I asked to come along, I had something rather different in mind.\"\n" +
                "\"I'm beginning to wonder what sort of song you expect me to write about you.\"");

            DialogueNode Resolve(DialogueManager dm, Skill skill, int dc)
            {
                Character player = dm.Initiater!;
                Roll roll = new Roll(player.GetModifer(skill), RollType.SkillCheck, player);
                bool success = roll.GetSum() >= dc;
                _ = player.Soul.SendAsync($"You rolled {roll} ({skill} vs DC {dc}) and {(success ? "succeeded" : "failed")}.");
                if (skill == Skill.Intimidation)
                {
                    bard.ModifyPersonalRelationshipAndBroadcast(player, -1);
                    if (!success)
                        return FelendrikLeaves("Yes. That's rather my point.");

                    player.AddFlag(new Flag(FlagKey.IntimidatedCompanion, bard.Id));
                    return new DialogueNode(d => $"{bard.Name} swallows.\n\"Of course. Where to next?\"");
                }
                if (!success)
                    return FelendrikLeaves("I'm afraid I've heard that one before.");

                return new DialogueNode("One more verse, then. Let's see how it goes.");
            }

            confrontation.AddChoice("[Persuasion] You've seen the worst of me. Give me a chance to show you the rest.",
                dm => Resolve(dm, Skill.Persuasion, dc: 8));
            confrontation.AddChoice("[Intimidation] You've seen what happens to people who cross me.",
                dm => Resolve(dm, Skill.Intimidation, dc: 6));
            confrontation.AddChoice("Perhaps we'd be better off going our separate ways.",
                dm => FelendrikLeaves("Perhaps we would."));
            return confrontation;
        }

        private static DialogueNode FelendrikMemory()
        {
            DialogueNode whistle = new DialogueNode(dm =>
                $"{dm.SpeakingCharacter.Name} whistles two low notes. He waits, listening.\n" +
                "A moment passes.\n\"Old habit. Sorry.\"");
            DialogueNode memory = new DialogueNode(dm =>
                $"{dm.SpeakingCharacter.Name} says: \"A bard I used to travel with. Whenever we lost sight of each other " +
                "in a fight, we'd do that. Two notes, and the other would whistle a third.\"\n" +
                "He smiles faintly.\n\"She could make even that sound like music.\"");
            DialogueNode answer = new DialogueNode(dm =>
                $"{dm.Initiater!.Name} whistles a third note.\n" +
                $"{dm.SpeakingCharacter.Name} goes very still. For a moment, he seems unable to look at {dm.Initiater.Name}.\n" +
                "\"Thank you.\"");
            answer.OnAfterEvent = dm => dm.SpeakingCharacter.ModifyPersonalRelationshipAndBroadcast(dm.Initiater!, 1);

            whistle.AddChoice("Who were you expecting to answer?", memory);
            memory.AddChoice("You miss her.", new DialogueNode(
                "Terribly. Though I doubt she'd be particularly pleased to hear me say it."));
            memory.AddChoice("Was she a good bard?", new DialogueNode(dm =>
                $"{dm.SpeakingCharacter.Name} says: \"Better than me.\"\n" +
                "He looks down at his instrument.\n\"You've probably heard more of her songs than you realise.\""));
            memory.AddChoice("Whistle a third note.", answer);
            memory.AddChoice("What happened to her?", new DialogueNode(
                "I've spent a good many years trying not to think about that."));
            return whistle;
        }

        private static DialogueNode KettleRunner()
        {
            DialogueNode greeting = new DialogueNode("Name's Grib. Kettle Runner.");
            greeting.AddChoice("What does a Kettle Runner do?", new DialogueNode(
                "I fetch things for the kettles. Mostly berries."));

            DialogueNode hurry = new DialogueNode("Can't stop. Thrum's waiting. Nice talking to you.");
            DialogueNode basket = new DialogueNode(
                "Nothing. And if anyone in Goldfield asks, I found it on the ground.");
            DialogueNode warning = new DialogueNode(dm =>
                dm.SpeakingCharacter.GetMainHand() is Sword or Dagger || dm.SpeakingCharacter.GetOffHand() is Sword or Dagger
                ? $"{dm.SpeakingCharacter.Name} tightens his grip on his blade. \"Goldberries. There. Ask me one more question and I'll stick you.\""
                : $"{dm.SpeakingCharacter.Name} balls his hands into fists. \"Goldberries. There. Ask me one more question and I'll hit you.\"");
            DialogueNode attack = new DialogueNode("I warned you!");
            attack.OnAfterEvent = dm => dm.Initiater!.SetEnableCombatWith(dm.SpeakingCharacter);

            DialogueNode farewell = new DialogueNode("Right. Good. Off I go.");
            hurry.AddChoice("What's in the basket?", basket);
            hurry.AddChoice("I'll let you get on with it.", farewell);
            basket.AddChoice("You found nothing on the ground?", warning);
            basket.AddChoice("Didn't see a thing.", farewell);
            warning.AddChoice("Who are the berries for?", attack);
            warning.AddChoice("All right. No more questions.", farewell);

            greeting.OnBeforeEvent = dm =>
            {
                if (dm.SpeakingCharacter.Inventory.Items.Any(item => item.Name == Names.Goldberry))
                    dm.CurrentNode = hurry;
            };
            return greeting;
        }

        private static DialogueNode MarrowMiller()
        {
            DialogueNode greeting = new DialogueNode(dm =>
                $"{dm.SpeakingCharacter.Name} cups a hand behind one ear. \"What? Face me when you talk. I can read lips. Mostly.\"");

            DialogueNode meal = new DialogueNode(
                "Fine meal goes in the kettles. Binds the fat to the muck. Otherwise the fat floats off and the muck " +
                "sinks and all we've done is wash a pig.");
            meal.AddChoice("What happens to the coarse stuff?", new DialogueNode(
                "Gorg used to send it through twice. Now we call it grit and put it on the plank walk. " +
                "First winter I've kept all my teeth."));
            greeting.AddChoice("What do the Keepers use bone meal for?", meal);

            DialogueNode jam = new DialogueNode(dm =>
                $"{dm.SpeakingCharacter.Name} presses two fingers to the floorboards. \"Sometimes the teeth catch. " +
                "Wheel pulls hard enough, they come loose. It's the three little taps in between I don't like.\"");
            jam.AddChoice("Have you looked inside?", new DialogueNode(
                "Aye. Empty. So I tapped three times on the casing and put my cheek up against it. " +
                "That's how I lost the hearing on this side."));
            greeting.AddChoice("Does the mill ever stop?", jam);

            DialogueNode MillingChoice(bool all)
            {
                DialogueNode choice = new DialogueNode("");
                choice.OnBeforeEvent = dm =>
                {
                    if (dm.Initiater is not Character player)
                        return;

                    var skulls = player.Inventory.Items.Where(item => item.Name == Names.WolfSkull);
                    var batch = (all ? skulls : skulls.Take(1)).ToList();
                    if (batch.Count == 0)
                    {
                        dm.CurrentNode = new DialogueNode("Can't grind thin air. Bring me a wolf skull and I'll make you some dust.");
                        return;
                    }

                    foreach (Item skull in batch)
                    {
                        player.LookBackFromItem(skull);
                        player.DestroyHeldItem(skull);
                        player.AddToInventory(BoneDust());
                    }

                    dm.CurrentNode = new DialogueNode(batch.Count == 1
                        ? "There. One wolf skull, one pouch of bone dust. Keep it dry."
                        : $"There you go. {Helpers.NumberToWord(batch.Count)} pouches of bone dust. Mind you don't breathe it in.");
                };
                return choice;
            }

            DialogueNode grindOne = MillingChoice(all: false);
            DialogueNode grindAll = MillingChoice(all: true);
            greeting.AddChoice("Can you grind wolf skulls into bone dust for me?", dm =>
            {
                int count = dm.Initiater?.Inventory.Items.Count(item => item.Name == Names.WolfSkull) ?? 0;
                if (count <= 1)
                    return grindOne;

                DialogueNode quantity = new DialogueNode(
                    $"I count {Helpers.NumberToWord(count).ToLowerInvariant()} wolf skulls in your pack. Want me to grind the lot or just one?");
                quantity.AddChoice("Just one, please.", grindOne);
                quantity.AddChoice("Grind them all.", grindAll);
                return quantity;
            });
            return greeting;
        }

        private static DialogueNode Shaman()
        {
            // The stressed-out opener
            DialogueNode n1 = new DialogueNode((dm) =>
            {
                return $"{dm.SpeakingCharacter.Name} slams his fist down onto a stack of wet parchment, causing his bone necklaces to clatter violently. " +
                       $"\"Do you mind?! I am trying to calculate the decay-velocity of the lower wetlands and Thrum hasn't sent up his afternoon log! " +
                       $"The Doctrine of the Great Rot expects a five percent increase in stagnation this quarter, and I am working with amateurs!\"";
            });

            // Node: Inquiring about the Doctrine / Management
            DialogueNode n2_doctrine = new DialogueNode((dm) =>
            {
                return $"\"What is it? It's administrative efficiency!\" {dm.SpeakingCharacter.Name} waves his quill wildly, leaving a trail of black dots in the air. " +
                       $"\"Solthera is dead. The old ecosystem is unsupported legacy code! We are transitioning the valley to an automated, mold-forward infrastructure. " +
                       $"But do the higher-ups supply more paddles? No! Do they fix the vat alignment? No! Just 'Gorg, optimize the rot!'\"";
            });

            // Node: Complaining about Thrum
            DialogueNode n2_thrum = new DialogueNode((dm) =>
            {
                return $"\"Thrum? Don't get me started on Thrum!\" {dm.SpeakingCharacter.Name} pulls at his hair, making his ornaments shake. " +
                       $"\"The man has zero vertical mobility drive. I tell him to stir clockwise for optimal spore distribution, and he just stares at me. " +
                       $"He's been 'quiet quitting' since the first age! If he weren't the only one who could survive the vat fumes, I'd outsource him to the goblins.\"";
            });

            // Node: Player threatens him
            DialogueNode n2_threat = new DialogueNode((dm) =>
            {
                return $"{dm.SpeakingCharacter.Name} freezes, looking at your weapon, then lets out a manic, high-pitched laugh. " +
                       $"\"Oh, brilliant. Go ahead! Kill the middleman! Let's see how the audit goes when the High Cultists arrive and find no one " +
                       $"has logged the carcass-to-muck ratios! Do you know how much paperwork an assassination causes? The supply chain will freeze!\"";
            });

            // Linking options to Node 1
            n1.AddChoice("What exactly is the 'Doctrine of the Great Rot'?", n2_doctrine);
            n1.AddChoice("Why don't you go down there and make Thrum do his job?", n2_thrum);
            n1.AddChoice("I'm here to put an end to your pollution, Shaman.", n2_threat);

            // Deep dive into the Bureaucracy
            DialogueNode n3_audit = new DialogueNode((dm) =>
            {
                return $"{dm.SpeakingCharacter.Name} scoffs, muttering under his breath as he scribbles a note. " +
                       $"\"The world ended, {OrcInsult(dm)}. Everyone is just trying to keep the lights on. The humans in Goldfield pretend they're still noble knights; " +
                       $"we catalog fungus. At least our metrics are honest. Now, if you're not going to hand me a ledger, get out of my office. The wind is ruining my margins.\"";
            });
            n2_doctrine.AddChoice("You're treating a holy apocalypse like a corporate audit.", n3_audit);

            DialogueNode n3_thrum_content = new DialogueNode((dm) =>
            {
                return $"\"Content?!\" {dm.SpeakingCharacter.Name} gasps, his quill snapping cleanly in his ink-stained fist. " +
                       $"\"That is exactly the problem! He has zero growth mindset! The whole valley is collapsing under systemic rot, " +
                       $"and his professional development goals are 'stir and sleep'?! If everyone had his complete lack of corporate synergy, " +
                       $"the Great Decay wouldn't even make it past the outer marshes by winter!\"";
            });
            n2_thrum.AddChoice("Honestly, I talked to him. He seems content just stirring.", n3_thrum_content);

            return n1;
        }

        private static string OrcInsult(DialogueManager dm)
        {
            if (dm.SpeakingCharacter.SpeakingTo != null)
            {
                if (dm.SpeakingCharacter.SpeakingTo.Kindred == Kindred.Human)
                    return "smooth-skin";
                else if (dm.SpeakingCharacter.SpeakingTo.Faction != dm.SpeakingCharacter.Faction)
                    return "outsider";
            }
            return "princess";
        }

        private static DialogueNode RotMinder()
        {
            // The deadpan opener
            DialogueNode n1 = new DialogueNode((dm) =>
            {
                return $"{dm.SpeakingCharacter.Name} doesn't look up from the cauldron. He just leans heavily on his paddle and sighs. " +
                       $"\"If you're going to kill me, do it clean. I don't want to bleed on the apron. The grease is impossible to get out.\"";
            });

            // Node: Inquiring about the vats / The downstream pollution
            DialogueNode n2_vats = new DialogueNode((dm) =>
            {
                return $"\"Boiling the blight-mash.\" {dm.SpeakingCharacter.Name} gives the sludge a lazy, wet stir. " +
                       $"\"The shamans like to preach about the Doctrine of the Great Rot up on the hill, but I'm the one who has to stir " +
                       $"the garbage down here so it flows downstream. Don't go into logistics.\"";
            });

            // Node: Epic confrontation / Tearing down the camp
            DialogueNode n2_camp = new DialogueNode((dm) =>
            {
                return $"\"Tear it down?\" {dm.SpeakingCharacter.Name} snorts, wiping sweat from his heavy brow. \"Go ahead. The walls are just woven brambles " +
                       $"and rot anyway. Might save me the trouble of sweeping. Just don't knock the vat over, or the shaman will make " +
                       $"me re-boil the whole batch.\"";
            });

            // Node: Direct hostility / Intimidation
            DialogueNode n2_threat = new DialogueNode((dm) =>
            {
                return $"{dm.SpeakingCharacter.Name} slowly blinks his tired eyes at you. \"Buddy, my lower back is gone and I've been smelling boiled " +
                       $"carcasses since sunrise. You think a sword scares me? Go ahead. It's an early clock-out.\"";
            });

            // Hooking the choices to the first node
            n1.AddChoice("What exactly is stewing in these cauldrons?", n2_vats);
            n1.AddChoice(new DialogueChoice("Could you dip one of my goldberries in the kettle?", dm =>
            {
                Character player = dm.Initiater!;
                Character thrum = dm.SpeakingCharacter;
                Item? berry = player.Inventory.Items.FirstOrDefault(i => i.Name == Names.Goldberry);
                if (berry == null || thrum.CurrentRoom.GetItemById(Ids.ClayVats) is not Item vats ||
                    thrum.IsInGroupWith(vats) != true)
                    return new DialogueNode("I need a berry and a kettle. Count 'em.");

                player.LookBackFromItem(berry);
                player.DestroyHeldItem(berry);
                player.AddToInventory(new Item(Names.PoisonedGoldberry,
                    "Black mash clings to the wrinkles of a goldberry. It smells sickly sweet.", 0.3));
                return new DialogueNode(d => $"{d.SpeakingCharacter.Name} dips the berry in the bubbling mash and hands it back. " +
                    "\"Saw a grave rat eat one of those once. Went stiff as a board. " +
                    "Didn't make a sound till Grib dropped it.\"");
            }, dm => dm.SpeakingCharacter.CurrentRoom.GetItemById(Ids.ClayVats) is Item vats &&
                     dm.SpeakingCharacter.IsInGroupWith(vats) == true &&
                     dm.Initiater!.Inventory.Items.Any(i => i.Name == Names.Goldberry)));
            n1.AddChoice("Is Grib really going to get a turn with the paddle?", new DialogueNode(
                "Told him he could hold it when I was done stirring. Six months ago, that was."));
            n1.AddChoice("I am here to tear this camp to the ground.", n2_camp);
            n1.AddChoice("Stand aside, orc. Your end has come.", n2_threat);

            DialogueNode n3_purpose = new DialogueNode((dm) =>
            {
                return $"\"The grand plan? Ask the boys with the bone necklaces up top,\" {dm.SpeakingCharacter.Name} grunts, leaning his weight back onto the paddle. " +
                       $"\"Something about breaking the valley's spirit from the roots up. Personally, I think they just like the smell. " +
                       $"I don't get paid to think. I get paid in moldy hardtack to keep the fire hot.\"";
            });

            DialogueNode n3_quit = new DialogueNode((dm) =>
            {
                return $"{dm.SpeakingCharacter.Name} looks at you for a long, flat beat, then looks back at the vat. " +
                       $"\"And go where? The other camps are exactly like this one, just with pointier spikes and worse hours. " +
                       $"At least down here by the creek, nobody expects me to march. I stir, I sleep, I repeat. There are worse gigs.\"";
            });

            n2_vats.AddChoice("Why poison the downstream water supply on purpose?", n3_purpose);
            n2_vats.AddChoice("You know you don't have to stay here and do this, right?", n3_quit);

            return n1;
        }

        private static DialogueNode CaretakerTempleOfLorath()
        {
            DialogueNode n1 = new DialogueNode(
                 "The harvest has not failed. It has only changed its way of coming."
             );

            DialogueNode n2_faith = new DialogueNode(
                "Yes... yes. Lorath will guide us."
            );

            DialogueNode n2_discomfort = new DialogueNode(
                "It is not reassuring because I cannot tell what the harvest is becoming. But do not take that worry to the town."
            );

            DialogueNode n2_blessing = new DialogueNode(
                "Of course, my child."
            );
            n2_blessing.OnAfterEvent = (dm) =>
            {
                Effect effect = new Effect();
                effect.LightRadiusModifer = Light.Dim;
                effect.rollModifiers.Add(new RollModifier(RollType.Attack, 1));
                BuffDebuff buff = new BuffDebuff("Blessed by Lorath", 1200, effect);
                if (dm.SpeakingCharacter.SpeakingTo != null)
                {
                    dm.SpeakingCharacter.SpeakingTo.AddBuffDebuff(buff);
                    dm.SpeakingCharacter.CurrentRoom.BroadcastToSoulsInRoom(
                        $"{dm.SpeakingCharacter.Name} places his hands gently upon {dm.SpeakingCharacter.SpeakingTo.Name}'s shoulders and murmurs: \"Bless this one, in whom we place our trust, to carry out your divine will in your holy name.\"" +
                        $"\n* {dm.SpeakingCharacter.SpeakingTo.Name} feels a quiet blessing of Lorath settle upon them. *");
                }
            };

            DialogueNode n2_beg = new DialogueNode("I am sorry, my child. The temple has little to spare."); 
            
            n2_beg.OnBeforeEvent = (dm) => { 
                if (dm.SpeakingCharacter.SpeakingTo == null) 
                    return; 
                double totalGold = dm.SpeakingCharacter.GetTotalCoinValue(); 
                if (totalGold > 10) 
                { 
                    dm.SpeakingCharacter.TransferCoinTo(dm.SpeakingCharacter.SpeakingTo, 10, 0); 
                    dm.CurrentNode = new DialogueNode("Of course, my child. Take 10 gold pieces, and may Lorath see you through."); 
                } 
            };


            DialogueNode n2_give = new DialogueNode(
                "That is generous, my child. Lorath will surely put it to good use."
            );

            n2_give.OnBeforeEvent = (dm) =>
            {
                if (dm.SpeakingCharacter.SpeakingTo == null)
                    return;

                double totalGold = dm.SpeakingCharacter.SpeakingTo.GetTotalCoinValue();

                if (totalGold >= 20)
                {
                    dm.SpeakingCharacter.SpeakingTo.TransferCoinTo(
                        dm.SpeakingCharacter,
                        20,
                        0
                    );

                    dm.SpeakingCharacter.SpeakingTo.ModifyRelationshipTo(dm.SpeakingCharacter, -1);
                    dm.CurrentNode = new DialogueNode(
                        "Thank you, my child. May Lorath remember your generosity."
                    );
                    
                }
            };

            n1.AddChoice("That is not reassuring.", n2_discomfort);
            n1.AddChoice("Lorath will see it through.", n2_faith);
            n1.AddChoice("Father, would you grant me a blessing in these trying times?", n2_blessing);
            //n1.AddChoice("Could you spare a coin for a poor soul?", n2_beg);

            DialogueNode missingBook = new DialogueNode(
                "The book has gone missing!"
            );


            DialogueNode initNode = new DialogueNode("");
            initNode.OnBeforeEvent = (dm) =>
            {

                Item? alter = dm.SpeakingCharacter.CurrentRoom.GetItemById(Ids.templeOfLorath_altar);
                if (alter != null)
                { 
                    bool hasBook = alter.Items.Any(i => i.Name == Names.TheTeachingsofLorath);

                    if (hasBook)
                    {
                        dm.CurrentNode = n1;

                        Character caretaker = dm.SpeakingCharacter;
                        if (dm.SpeakingCharacter.SpeakingTo == null)
                            return;
                        Character speakingPlayer = dm.SpeakingCharacter.SpeakingTo;
                        double speakingPlayerCoins = speakingPlayer.GetTotalCoinValue();

                        if (speakingPlayerCoins >= 20)                       
                            dm.CurrentNode.AddChoice("I would like to give 20 gold to the temple.", n2_give);

                        if (speakingPlayerCoins < 10)
                            dm.CurrentNode.AddChoice("Could you spare a coin for a poor soul?", n2_beg);
                        else
                        {
                            dm.CurrentNode.AddChoice("Could you spare a coin for a poor soul? (Deception)", n2_beg);
                            n2_beg.OnBeforeEvent = (dm) =>
                            {
                                Roll deceptionRoll = new Roll(speakingPlayer.GetModifer(Skill.Deception), RollType.SkillCheck, speakingPlayer);
                                
                                if (deceptionRoll.GetSum() >= caretaker.GetPassiveDC(Skill.Insight))
                                {
                                    _ = speakingPlayer.Soul.SendAsync($"You rolled {deceptionRoll} on your deception check and succeeded.");

                                    if (caretaker.GetTotalCoinValue() > 10)
                                    {
                                        caretaker.TransferCoinTo(speakingPlayer, 10, 0);
                                        dm.CurrentNode = new DialogueNode(
                                            (dm) => { return $"{caretaker.Name} eyes you suspiciously and says: \"Of course, my child. Please take 10 gold pieces.\""; });
                                    }
                                }
                                else
                                {
                                    _ = speakingPlayer.Soul.SendAsync($"You rolled {deceptionRoll} on your deception check and failed.");
                                    speakingPlayer.ModifyRelationshipTo(caretaker, -1);
                                    dm.CurrentNode = new DialogueNode("Please don't mock Lorath... I'm sure you have coins in your pocket.");
                                    
                                }
                            };
                        }

                            return;
                    }
                }

                dm.CurrentNode = missingBook;
            };

            return initNode;
        }
    }
}
