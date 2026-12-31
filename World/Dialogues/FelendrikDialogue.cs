using fire_ash_server.Dialogue;
using fire_ash_server.Enums;
using fire_ash_server.Props;
using fire_ash_server.Props.Items;

namespace fire_ash_server.World
{
    internal static class FelendrikDialogue
    {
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

        private const int ConfrontationThreshold = -2;
        private const int DepartureThreshold = -5;

        public static DialogueNode Greeting()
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
                    dm => dm.SpeakingCharacter.GetPersonalRelationship(dm.Initiater!) <= ConfrontationThreshold ? refusal : join);
                offer.AddChoice("I'll be travelling alone for now.", new DialogueNode("Safe travels, then. Mind you remember the good bits."));
            }

            var (travelling, laterTravelling) = Travelling();
            DialogueNode entry = new DialogueNode("");
            entry.OnBeforeEvent = dm =>
            {
                if (dm.SpeakingCharacter.LeaderId != null)
                {
                    if (dm.SpeakingCharacter.LeaderId != dm.Initiater!.Id)
                        dm.CurrentNode = new DialogueNode("I've promised someone my company. Poor soul.");
                    else
                        dm.CurrentNode = dm.Initiater.HasFlag(FlagKey.HelpedFelendrikWithSong, dm.SpeakingCharacter.Id)
                            ? laterTravelling : travelling;
                }
                else if (dm.SpeakingCharacter.GetPersonalRelationship(dm.Initiater!) <= ConfrontationThreshold)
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

        private static (DialogueNode First, DialogueNode Later) Travelling()
        {
            DialogueNode greeting = new DialogueNode("Have you got a moment? I've written a perfectly good line and I can't stand it.");
            DialogueNode laterGreeting = new DialogueNode("Oh, hello. I was trying to remember where I put that rhyme for 'debt'.");

            var verse = new DialogueNode(
                "A woman at the inn used to buy two drinks every evening. She'd sit with both until closing. " +
                "I've written that she raised the second glass to a man lost at sea. It rhymes. The trouble is she never touched it.");
            verse.AddChoice("Leave the glass on the table.", SongAdvice(
                "Then I have to leave the last line empty. I suppose that's what she did, every night.", 1));
            verse.AddChoice("Keep the toast. Give the room something to sing.", SongAdvice(
                "That's what I thought. It's a good line. I wish I'd asked her who the drink was for.", 0));
            verse.AddChoice("You don't have to turn her into a song.", SongAdvice(
                "No. I could just buy her a drink next time. Though I've a terrible feeling she'd ask for two.", 0));
            greeting.AddChoice("Let's hear the line.", verse);
            laterGreeting.AddChoice("Found anything worth singing about?", new DialogueNode(
                "Plenty. I used to finish a verse before I knew what it was about. " +
                "Lately I've been trying to leave a little room at the end."));

            var whistle = new DialogueNode(
                "She used to answer it from the next room at an inn. I'd lose sight of her for ten seconds and there it was. " +
                "Once the landlord heard and whistled back. She made him do it again until he got the note right.");
            whistle.AddChoice("Would you like me to learn it?", new DialogueNode(
                "Two notes means it's me. If you hear them, whistle once. Doesn't matter what note you use."));
            whistle.AddChoice("Do you still listen for her?", new DialogueNode(
                "Sometimes I think I hear her before I've even whistled. Usually it's a bird. Once it was a kettle."));

            foreach (var opening in new[] { greeting, laterGreeting })
            {
                opening.AddChoice(new DialogueChoice("Did she ever answer your whistle outside of a fight?", _ => whistle,
                    dm => dm.Initiater!.HasFlag(FlagKey.HeardFelendrikWhistleStory, dm.SpeakingCharacter.Id)));
                opening.AddChoice("Let's keep moving.", new DialogueNode("Lead on. I'll try the line under my breath."));
                opening.AddChoice("We should part ways here.", Leaves(
                    "I'll head back to the Golden Hearth Inn. Come by sometime. You might hear yourself in a verse."));
            }
            return (greeting, laterGreeting);

            static DialogueNode SongAdvice(string reply, int approval) => new DialogueNode(reply)
            {
                OnAfterEvent = dm =>
                {
                    Character player = dm.Initiater!;
                    Character bard = dm.SpeakingCharacter;
                    if (player.HasFlag(FlagKey.HelpedFelendrikWithSong, bard.Id))
                        return;

                    player.AddFlag(new Flag(FlagKey.HelpedFelendrikWithSong, bard.Id));
                    bard.ModifyPersonalRelationshipAndBroadcast(player, approval);
                }
            };
        }

        public static DialogueNode? AfterCombat(Character bard, Character player)
        {
            int approval = bard.GetPersonalRelationship(player);
            int departureThreshold = DepartureThreshold;
            if (player.HasFlag(FlagKey.IntimidatedCompanion, bard.Id))
                departureThreshold--;

            if (approval <= departureThreshold)
                return Leaves("I told myself I'd speak up the next time I knew something was wrong. " +
                    "Took me long enough. I'm going back to the Golden Hearth Inn.");

            if (approval <= ConfrontationThreshold && !player.HasFlag(FlagKey.CompanionConfrontation, bard.Id))
            {
                player.AddFlag(new Flag(FlagKey.CompanionConfrontation, bard.Id));
                return Confrontation(bard);
            }

            if (player.HasFlag(FlagKey.FirstCombatTogether, bard.Id))
                return null;

            player.AddFlag(new Flag(FlagKey.FirstCombatTogether, bard.Id));
            return Memory();
        }

        private static DialogueNode Leaves(string reply)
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

        private static DialogueNode Confrontation(Character bard)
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
                        return Leaves("Yes. That's rather my point.");

                    player.AddFlag(new Flag(FlagKey.IntimidatedCompanion, bard.Id));
                    return new DialogueNode(d => $"{bard.Name} swallows.\n\"Of course. Where to next?\"");
                }
                if (!success)
                    return Leaves("I'm afraid I've heard that one before.");

                return new DialogueNode("One more verse, then. Let's see how it goes.");
            }

            confrontation.AddChoice("You've seen the worst of me. Give me a chance to show you the rest. (Persuasion)",
                dm => Resolve(dm, Skill.Persuasion, dc: 8));
            confrontation.AddChoice("You've seen what happens to people who cross me. (Intimidation)",
                dm => Resolve(dm, Skill.Intimidation, dc: 6));
            confrontation.AddChoice("Perhaps we'd be better off going our separate ways.",
                dm => Leaves("Perhaps we would."));
            return confrontation;
        }

        private static DialogueNode Memory()
        {
            DialogueNode whistle = new DialogueNode(dm =>
                $"{dm.SpeakingCharacter.Name} whistles two low notes. He waits, listening.\n" +
                "A moment passes.\n\"Old habit. Sorry.\"");
            DialogueNode memory = new DialogueNode(dm =>
                $"{dm.SpeakingCharacter.Name} says: \"A bard I used to travel with. Whenever we lost sight of each other " +
                "in a fight, we'd do that. Two notes, and the other would whistle a third.\"\n" +
                "He smiles faintly.\n\"She could make even that sound like music.\"")
            {
                OnAfterEvent = dm => dm.Initiater!.AddFlag(new Flag(FlagKey.HeardFelendrikWhistleStory, dm.SpeakingCharacter.Id))
            };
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
    }
}
