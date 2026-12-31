using fire_ash_server.Dialogue;
using fire_ash_server.Enums;
using fire_ash_server.Props;
using fire_ash_server.Props.Items;
using fire_ash_server.World.Goldfield.Cave;

namespace fire_ash_server.World
{
    internal static class WickDialogue
    {
        internal static string? Refusal(Character wick, Character player)
        {
            if (wick.GetRelationshipStatus(player) == RelationshipStatus.bad)
                return "The Court knows you. You're not coming through.";

            int approval = wick.GetPersonalRelationship(player);
            if (approval <= -3 || (approval < 0 && !player.HasFlag(FlagKey.GrantedPassage, wick.Id)))
                return "Keep your money. I wouldn't let you through for a purse full of gold.";
            return null;
        }

        public static DialogueNode Greeting()
        {
            static void PayToll(DialogueManager dm)
            {
                Character player = dm.Initiater!;
                player.AddFlag(new Flag(FlagKey.GrantedPassage, dm.SpeakingCharacter.Id));
                player.AddFlag(new Flag(FlagKey.PaidWicksToll, Program.WorldSoul.GetRoom(RoomKey.ThievesDen).Id));
            }

            const string petition = "'WE CALL UPON PRINCESS VEY TO READ THE FLOOD ACCOUNTS ALOUD.'";
            DialogueNode opening = new DialogueNode(_ =>
                "Wick dips a quill in ink and offers it across the counter. His other hand holds a long sheet of paper folded neatly in half.\n" +
                "\"Welcome to the Penny Court. Toll's a penny. Make your mark here and I'll waive it.\"");
            DialogueNode caught = new DialogueNode(_ =>
                "Wick hesitates, then lifts his thumb from the fold.\n" +
                "\"Oh, very well. But hear me out before you decide.\"\n" +
                $"He opens the sheet. {petition}");
            const string floodStory =
                "My mother had a workshop down by the river. Twenty years ago, the whole place flooded. " +
                "She was one of nine who held the sluice gate shut while the rest of us got out.\n\n" +
                "All nine drowned.\n\n" +
                "Vey's father promised ten gold to each family. We never saw a coin. " +
                "Somewhere in those accounts it ought to say where the money went. I want Vey to read that bit out loud.";
            var appeal = new DialogueNode(floodStory);
            DialogueNode names = new DialogueNode(_ =>
                "Wick runs a finger down the list.\n" +
                "\"See all those crosses? Every one of them saved a penny. You'd be surprised how few people ask what they're signing.\"");
            var folded = new DialogueNode(_ =>
                "Wick presses the fold flat with his thumb.\n\"That's the half I fill in. Your half's right here.\"");
            folded.OnAfterEvent = dm => dm.Initiater!.AddFlag(new Flag(FlagKey.WickRefusedToShowPetition, dm.SpeakingCharacter.Id));
            var stillFolded = new DialogueNode(_ =>
                "Wick slides the folded sheet across the counter, keeping a thumb on the crease.\n\"A penny or a mark.\"");
            var askToSee = new DialogueChoice("Let me see the top half first. (Persuasion)", dm =>
                PassesCheck(dm.Initiater!, Skill.Persuasion, dc: 8) ? caught : folded,
                dm => !dm.Initiater!.HasFlag(FlagKey.WickRefusedToShowPetition, dm.SpeakingCharacter.Id));
            opening.AddChoice(askToSee);
            stillFolded.AddChoice(askToSee);
            var penny = new DialogueNode(_ =>
                "Wick slides a clipped copper penny across the counter.\n" +
                "\"Here. Borrow mine. Nobody's taken copper in years.\"\n" +
                "He holds out his other hand.");
            static DialogueChoice PayWith(string option, string coinName, string reaction)
            {
                return new DialogueChoice(option, dm =>
                {
                    Item? coin = dm.Initiater!.Inventory.Items.FirstOrDefault(i => i.Name == coinName);
                    if (coin == null)
                        return new DialogueNode("Come back when you've found it.");
                    dm.SpeakingCharacter.AddToInventory(coin);
                    return new DialogueNode(_ => reaction) { OnAfterEvent = PayToll };
                }, dm => dm.Initiater!.Inventory.Items.Any(i => i.Name == coinName));
            }
            var pay = PayWith("Pay Wick with a Copper Penny.", Names.CopperPenny,
                "Wick turns the coin over twice.\n\"Still a few of these knocking about, then. Go on through.\"");
            var returnPenny = PayWith("Pay Wick with his own penny.", Names.WicksPenny,
                "Wick examines the penny, then looks at you.\n\"I'm going to do us both a favour and refrain from asking where you got this.\"");
            var noPenny = new DialogueNode(_ =>
                "Wick reaches for his pocket, then stops.\n" +
                "\"I'd lend you mine, but somebody took the lending part rather loosely.\"\nHe lays the sheet flat on the counter.\n" + petition);
            noPenny.AddChoice("What's the petition for?", appeal);
            noPenny.AddChoice("I'll come back later.", new DialogueNode("Mind the planks."));
            var borrow = new DialogueChoice("I haven't got a penny.",
                dm => dm.SpeakingCharacter.Inventory.Items.Any(i => i.Name == Names.WicksPenny) ? penny : noPenny,
                dm => !dm.Initiater!.HasFlag(FlagKey.WickRefusedToShowPetition, dm.SpeakingCharacter.Id)
                    && !dm.Initiater.Inventory.Items.Any(i => i.Name is Names.CopperPenny or Names.WicksPenny));
            var paidToll = new DialogueNode(_ =>
                "Wick takes the penny back and enters a neat little stroke in a book.\n" +
                "\"That little fellow's paid more tolls than most folk earn in a lifetime. Through you go.\"\n" +
                "He lays the sheet flat on the counter, this time with the heading in plain sight.\n" +
                $"{petition}\n" +
                "\"Any chance you'd sign it anyway?\"") { OnAfterEvent = PayToll };
            penny.AddChoice("Drop the penny into his waiting hand.", paidToll);
            var keep = new DialogueNode(_ =>
                "Wick's smile slips.\n" +
                "\"That was my mother's. See the little nick beside the king's nose? I'd know it anywhere.\"");
            penny.AddChoice("Close your hand around the penny. \"Think I'll keep it.\"", keep);
            keep.AddChoice("Give it back. \"Sorry. I was only teasing.\"", paidToll);
            keep.AddChoice("Pocket the penny.", dm =>
            {
                Character wick = dm.SpeakingCharacter;
                Character player = dm.Initiater!;
                Item? coin = wick.Inventory.Items.FirstOrDefault(i => i.Name == Names.WicksPenny);
                if (coin == null)
                    return noPenny;

                player.AddToInventory(coin);
                return new DialogueNode(_ =>
                    "Wick holds out his hand a moment longer. Then he steps into the passage.\n" +
                    "\"You'll fit right in here. Shame I'm not letting you in.\"")
                {
                    OnAfterEvent = _ => wick.ModifyPersonalRelationshipAndBroadcast(player, -2)
                };
            });
            paidToll.AddChoice("I'll hear you out.", appeal);
            paidToll.AddChoice("Business good today?", new DialogueNode(
                "Best day since the Princess abolished the toll."));
            var tricked = new DialogueNode(dm =>
                $"{dm.Initiater!.Name} makes a mark. Wick lifts the sheet to blow on the ink. " +
                "The top half falls open, revealing the heading.\n" +
                $"{petition}\n" +
                "Wick peers over the paper.\n\"You saw that, didn't you?\"");
            foreach (var node in new[] { caught, noPenny, tricked })
                node.OnAfterEvent = dm => dm.Initiater!.AddFlag(new Flag(FlagKey.SeenFloodPetition, dm.SpeakingCharacter.Id));

            foreach (var node in new[] { opening, folded, stillFolded })
            {
                node.AddChoice(pay);
                node.AddChoice(returnPenny);
                node.AddChoice(borrow);
                node.AddChoice("Make a mark.", tricked);
                node.AddChoice("I'm not putting my mark on anything.", new DialogueNode(
                    "Then it's a penny to get in. I'll be here when you've made up your mind."));
            }
            var explain = new DialogueNode(floodStory);
            tricked.AddChoice("You've got until the ink dries to explain yourself.", explain);
            var strike = new DialogueNode(_ =>
                "Wick scratches out the mark with the tip of the quill.\n\"Fair enough. Still a penny to get in, mind.\"");
            var unmoved = new DialogueNode(_ =>
                "Wick scratches out the mark and lays the quill down.\n" +
                "\"There. You've got your wish. Now find another way in.\"")
            {
                OnAfterEvent = dm => dm.SpeakingCharacter.ModifyPersonalRelationshipAndBroadcast(dm.Initiater!, -1)
            };
            static bool PassesCheck(Character player, Skill skill, int dc)
            {
                Roll roll = new Roll(player.GetModifer(skill), RollType.SkillCheck, player);
                bool success = roll.GetSum() >= dc;
                _ = player.Soul.SendAsync($"You rolled {roll} ({skill} vs DC {dc}) and {(success ? "succeeded" : "failed")}.");
                return success;
            }

            tricked.AddChoice("Strike my name off. Now. (Intimidation)", dm =>
            {
                Character player = dm.Initiater!;
                if (!PassesCheck(player, Skill.Intimidation, dc: 8))
                    return unmoved;

                return new DialogueNode(_ =>
                    "Wick scratches out the mark so hard the quill goes through the paper.\n\"There. Gone. Go on through.\"")
                {
                    OnAfterEvent = d =>
                    {
                        player.AddFlag(new Flag(FlagKey.GrantedPassage, d.SpeakingCharacter.Id));
                        d.SpeakingCharacter.ModifyPersonalRelationshipAndBroadcast(player, -1);
                    }
                };
            });
            caught.AddChoice("What's in those accounts?", appeal);
            caught.AddChoice("So you're tricking people into signing this?", names);
            names.AddChoice("What's so important that you'd go to all this trouble?", appeal);
            var defensive = new DialogueNode(_ =>
                "Wick folds the paper carefully.\n\"She's had twenty years to do the right thing. I think she's had a fair chance.\"");
            names.AddChoice("And what do you think the Princess will say when she finds out?", defensive);
            defensive.AddChoice("What should she have done?", appeal);
            defensive.AddChoice("You'll have to do this without my name.", new DialogueNode(
                "Fair enough. That's more of a choice than I gave the others."));
            var amused = new DialogueNode(_ =>
                "Wick allows himself a small smile.\n\"Thank you. Took me three weeks to work out how to fold it.\"");
            names.AddChoice("I have to admit, that's rather clever.", amused);
            amused.AddChoice("All right, you've got my attention. What's this about?", appeal);
            amused.AddChoice("Still not signing it.", new DialogueNode("Worth a try."));

            static void SignPetition(DialogueManager dm)
            {
                Character player = dm.Initiater!;
                player.AddFlag(new Flag(FlagKey.SignedFloodPetition, Program.WorldSoul.GetRoom(RoomKey.ThievesDen).Id));
                player.AddFlag(new Flag(FlagKey.GrantedPassage, dm.SpeakingCharacter.Id));
                dm.SpeakingCharacter.ModifyPersonalRelationshipAndBroadcast(player, 1);
            }

            var sign = new DialogueNode(dm =>
                $"{dm.Initiater!.Name} signs beneath the petition. Wick stares at the signature.\n" +
                "\"I'll put a little star beside yours. Means you knew what you were signing. Through you go.\"")
            {
                OnAfterEvent = SignPetition
            };
            var oldMark = new DialogueNode(_ =>
                "Wick stops the quill with a finger.\n\"Wait. You're already on the list.\"\n" +
                "He looks up at you, then back at the page.\n\"That's odd. Well, through you go, then.\"")
            {
                OnAfterEvent = dm => dm.Initiater!.AddFlag(new Flag(FlagKey.GrantedPassage, dm.SpeakingCharacter.Id))
            };
            foreach (var node in new[] { tricked, sign })
                node.OnBeforeEvent = dm =>
                {
                    if (ThievesDen.KnowsFate(dm.Initiater!) &&
                        dm.Initiater!.HasFlag(FlagKey.SignedFloodPetition, Program.WorldSoul.GetRoom(RoomKey.ThievesDen).Id))
                        dm.CurrentNode = oldMark;
                };
            appeal.AddChoice("I'll put my name to it.", sign);
            var keepMark = new DialogueNode(_ =>
                "Wick dips his quill and draws a little star beside the mark.\n" +
                "\"So I know who said yes. Go on through.\"")
            {
                OnAfterEvent = SignPetition
            };
            tricked.AddChoice("I did. You can keep the mark. I just want to get through.", keepMark);
            explain.AddChoice("Leave my mark where it is.", keepMark);
            explain.AddChoice("I'm sorry about your mother. Cross my name out.", strike);
            appeal.AddChoice("I'm sorry, Wick. I won't sign.", new DialogueNode(_ =>
                "Wick folds the sheet in half again.\n\"Thanks for hearing me out.\""));

            var threat = new DialogueChoice("One gold and I forget you tried this. (Intimidation)", dm =>
            {
                Character wick = dm.SpeakingCharacter;
                Character player = dm.Initiater!;
                string reaction;
                if (!PassesCheck(player, Skill.Intimidation, dc: 10))
                    reaction = "Wick leans across the counter.\n\"And who exactly are you going to report me to? The thieves?\"";
                else if (wick.TransferCoinTo(player, 1, 0))
                    reaction = "Wick presses a gold piece into your palm.\n\"There. A gold piece richer and still on the wrong side of the counter.\"";
                else
                    reaction = "Wick turns out his pockets.\n\"Better tell the Princess, then. You'll have to shout. You're not coming through.\"";
                bool alreadyMarked = dm.CurrentNode == explain;
                if (alreadyMarked)
                    reaction += "\nWick folds the sheet away, the mark still on it.";
                return new DialogueNode(_ => reaction)
                {
                    OnAfterEvent = _ =>
                    {
                        if (alreadyMarked)
                            player.AddFlag(new Flag(FlagKey.SignedFloodPetition, Program.WorldSoul.GetRoom(RoomKey.ThievesDen).Id));
                        player.Flags.RemoveAll(f => f.Type == FlagKey.GrantedPassage && f.PropId == wick.Id);
                        wick.ModifyPersonalRelationshipAndBroadcast(player, -1);
                    }
                };
            }, dm => dm.CurrentNode == explain || dm.UsedChoices.Contains(askToSee));
            appeal.AddChoice(threat);
            explain.AddChoice(threat);

            DialogueNode returning = new DialogueNode(dm =>
            {
                Character wick = dm.SpeakingCharacter;
                string reply = !dm.Initiater!.HasFlag(FlagKey.GrantedPassage, wick.Id)
                    ? "Changed your mind about coming in?"
                    : dm.Initiater!.HasFlag(FlagKey.SignedFloodPetition, Program.WorldSoul.GetRoom(RoomKey.ThievesDen).Id)
                    ? "Ah, one of my willing signatories. Through you go."
                    : "I remember you. Go on through.";
                return $"Wick says: \"{reply}\"";
            });
            var admission = new DialogueNode(_ =>
                "Wick lays the whole sheet on the counter.\n" + petition + "\n\"A penny or a signature. Your choice.\"");
            admission.AddChoice(pay);
            admission.AddChoice(returnPenny);
            admission.AddChoice(borrow);
            admission.AddChoice("Tell me about the flood accounts.", appeal);
            admission.AddChoice("I'll sign it.", sign);
            admission.AddChoice("Forget it.", new DialogueNode("I'll keep the ink wet."));
            returning.AddChoice(new DialogueChoice("Will you let me through?",
                dm => dm.Initiater!.HasFlag(FlagKey.SeenFloodPetition, dm.SpeakingCharacter.Id) ? admission : stillFolded,
                dm => !dm.Initiater!.HasFlag(FlagKey.GrantedPassage, dm.SpeakingCharacter.Id)));
            var remember = new DialogueChoice("Wick. Do you remember me?", _ => new DialogueNode(_ =>
                "Wick studies your face.\n\"I remember trying to get the ink to dry. Then the water came over the counter.\"\n" +
                "A drop of water falls from his sleeve and blots the page.\n" +
                "\"Sorry. What did you say your name was?\"")
            {
                OnAfterEvent = d => d.Initiater!.AddFlag(new Flag(FlagKey.AskedWickToRemember, d.SpeakingCharacter.Id))
            }, dm => ThievesDen.KnowsFate(dm.Initiater!) &&
                !dm.Initiater!.HasFlag(FlagKey.AskedWickToRemember, dm.SpeakingCharacter.Id));
            opening.AddChoice(remember);
            returning.AddChoice(remember);
            var memory = new DialogueNode(_ =>
                "Wick puts down his quill.\n\"Up on her shoulders? Did she tell you what she held on to?\"")
            {
                OnAfterEvent = dm =>
                {
                    Character player = dm.Initiater!;
                    player.AddFlag(new Flag(FlagKey.ToldWickAboutAda, dm.SpeakingCharacter.Id));
                    dm.SpeakingCharacter.ModifyPersonalRelationshipAndBroadcast(player, 1);
                }
            };
            returning.AddChoice(new DialogueChoice("Tell Wick how his mother carried Vey out of the flood.", _ => memory,
                dm => dm.Initiater!.HasFlag(FlagKey.HeardAboutAda, Program.WorldSoul.GetRoom(RoomKey.ThievesDen).Id)
                    && !dm.Initiater!.HasFlag(FlagKey.ToldWickAboutAda, dm.SpeakingCharacter.Id)));
            memory.AddChoice("Her hair.", new DialogueNode(_ =>
                "Wick laughs.\n\"One plait in each hand. She used to let me steer.\""));
            memory.AddChoice("You ought to hear it from Vey.", new DialogueNode(_ =>
                "Wick sets a fine white quill aside.\n\"She likes the goose ones. I'll keep this for her.\""));
            returning.AddChoice("Who runs the place?", new DialogueNode(
                "Princess Vey. Head of the supper table, under the nine bowls. She's got the best chair in the house. She'll tell you it's a throne."));
            var river = new DialogueNode(_ =>
                "Wick says: \"The river. There's a little shrine to Nim down there. You can still get to the old workshops through the waterworks.\"\n" +
                "He glances towards the steps.\n" +
                "\"My mother had one down there. Haven't been back since the water came.\"");
            returning.AddChoice("What's down those steps?", river);
            river.AddChoice("Who's Nim?", new DialogueNode(_ =>
                "Wick says: \"God of thieves. On a good day you leave a coin in his hand. On a bad day you steal one.\"\n" +
                "He smiles.\n" +
                "\"Gold these days. When I was little, he always had a copper penny for me. Same little nick beside the king's nose. " +
                "Took me years to catch my mother putting it there.\""));
            river.AddChoice("I'll leave you to it.", new DialogueNode("Mind the steps. They get slippery near the bottom."));
            returning.AddChoice("I'll be on my way.", new DialogueNode("Mind the planks."));

            opening.OnBeforeEvent = dm =>
            {
                Character wick = dm.SpeakingCharacter;
                string? refusal = Refusal(wick, dm.Initiater!);
                if (refusal != null)
                {
                    dm.CurrentNode = new DialogueNode(refusal);
                    dm.CurrentNode.AddChoice(remember);
                }
                else if (dm.Initiater!.HasFlag(FlagKey.CompletedIntroduction, wick.Id))
                    dm.CurrentNode = returning;
            };
            opening.OnAfterEvent = dm => dm.Initiater!.AddFlag(new Flag(FlagKey.CompletedIntroduction, dm.SpeakingCharacter.Id));
            return opening;
        }
    }
}
