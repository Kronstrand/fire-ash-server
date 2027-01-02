using fire_ash_server.Dialogue;
using fire_ash_server.Enums;
using fire_ash_server.Props;
using fire_ash_server.Props.Items;
using fire_ash_server.World.Goldfield;
using fire_ash_server.World.Goldfield.Cave;

namespace fire_ash_server.World
{
    internal static class VeyDialogue
    {
        public static DialogueNode Greeting()
        {
            DialogueNode greeting = new DialogueNode(_ =>
                "Vey sets a gold piece on its edge and spins it down the table. Her eyes stay on you.\n" +
                "\"Tell me, stranger. What price would you put on your life?\"\n" +
                "The coin wobbles.\n" +
                "\"Suppose you died saving forty people. I give your family ten gold. " +
                "Would you call that a fair price?\"");
            const string promise = "My father promised their families ten gold apiece. " +
                "He said the flood took the money. My brother's been trying to prove him a liar ever since.";
            DialogueNode offer = new DialogueNode(
                "Twenty years ago, nine people stayed behind to hold a sluice gate shut. All forty of us got out of the workshops. " +
                "All nine drowned. " + promise);
            var priceless = new DialogueNode(_ =>
                "Vey catches the coin.\n\"Nine people gave theirs to save mine. And the lives of thirty-nine others.\"\n" +
                "She studies you.\n\"What do I owe them, then?\"");
            greeting.AddChoice("No amount of gold could pay for a life.", priceless);
            var families = new DialogueNode(_ =>
                "\"I know what they'd ask me in return. Where's the ten gold your father promised us?\"\n" +
                "Vey glances towards the bell loft.\n\"I could tell them. But by supper my brother Orren would know too.\"");
            priceless.AddChoice("Ask the families. They're the ones who lost someone.", families);
            var nothing = new DialogueNode("I wish I could believe that.");
            priceless.AddChoice("You owe them nothing.", nothing);
            nothing.AddChoice("Why can't you?", new DialogueNode(
                "Because I got to grow up. I was twelve when they drowned holding the sluice gate shut. " +
                promise) { Choices = offer.Choices });
            var free = new DialogueNode(_ =>
                "Vey catches the coin.\n\"And would that be enough for the family you left behind?\"");
            greeting.AddChoice("Forty lives for mine? That's payment enough.", free);
            free.AddChoice("You're thinking of someone in particular, aren't you?", offer);
            var provision = new DialogueNode(_ =>
                "Vey studies you for a moment.\n\"You sound like my father.\"");
            free.AddChoice("No. I'd want them provided for.", provision);
            var father = new DialogueNode("I used to think so.");
            provision.AddChoice("Is that a good thing?", father);
            father.AddChoice("What changed?", offer);
            provision.AddChoice("Did he put a price on someone's life, too?", offer);
            greeting.AddChoice("Ten gold would feed a family. That's worth something.", provision);
            greeting.AddChoice("I'm just passing through.", new DialogueNode("A pity. I had a much better question lined up."));

            var dilemma = new DialogueNode(_ =>
                "\"Paid the ransom. I'd have given them every coin in the Court.\"\n" +
                "Vey looks up at the bowls.\n\"Then he told the families the river took their money. I used to hate him for that.\"\n" +
                "She looks back at you.\n\"Now when they ask, I tell them the very same thing.\"");
            var admission = new DialogueNode(_ =>
                "\"The river didn't take the money.\"\n" +
                "Vey looks up towards the bell loft.\n" +
                "\"For twenty years I've been telling my brother Orren it did.\"");
            var protect = new DialogueNode(
                "Because the moment he finds out where it went, he'll blame himself for a choice Father made.");
            families.AddChoice("Why can't Orren know?", protect);
            admission.AddChoice("Why lie to him?", protect);
            DialogueNode bargain = new DialogueNode(_ =>
                "\"The overseer kept the accounts in a red ledger. Last I saw it, it was in his desk at the waterworks. " +
                "Ten gold if you put it in my hands. I'll burn it.\"\n" +
                "Vey sets the coin spinning again. She lets it wobble almost to a stop before she speaks.\n" +
                "\"Orren's in the bell loft. Give it to him and he'll read every word to the Court at supper.\"");
            protect.AddChoice("How are you going to keep him from finding out?", bargain);
            var truth = new DialogueNode("He does. So do the families. I wish that made it easier.");
            families.AddChoice("Doesn't he deserve to know?", truth);
            admission.AddChoice("Doesn't he deserve to know?", truth);
            protect.AddChoice("Doesn't he deserve to know?", truth);
            truth.AddChoice("Where could he find the truth?", bargain);
            truth.AddChoice("Then tell him yourself.", new DialogueNode("I've come close. Once I even got as far as the stairs."));
            bargain.OnBeforeEvent = dm =>
            {
                if (!ThievesDen.KnowsFate(dm.Initiater!))
                    return;
                bool burned = dm.Initiater!.HasFlag(FlagKey.LedgerBurned, Program.WorldSoul.GetRoom(RoomKey.ThievesDen).Id);
                dm.CurrentNode = new DialogueNode(_ => "Vey catches the coin and closes her hand around it.")
                {
                    OnAfterEvent = d => _ = d.Initiater!.Soul.SendAsync(burned
                        ? "A flake of ash falls from her cuff.\n\"I was going to ask you to fetch me a book.\"\n" +
                          "She rubs the ash between her fingers.\n\"Did I pay you?\""
                        : "Vey turns towards the tower.\n\"He's got as far as his own name.\"\n" +
                          "She waits, listening.\n\"How silly. I thought I heard my brother reading.\"")
                };
            };
            var lamp = new DialogueNode(_ =>
                "\"I went down there once with a lamp and a flask of oil.\"\n" +
                "Vey rubs a spot on the table with her sleeve.\n\"I spent an hour cleaning the mildew off the cover.\"");
            bargain.AddChoice("Why haven't you burned it yourself?", lamp);
            lamp.AddChoice("You want someone else to do it for you.", new DialogueNode("I want an end to it. That's what the ten gold's for."));
            lamp.AddChoice("I'll think about it.", new DialogueNode("Of course. That's how it starts."));
            offer.AddChoice("Do you think your brother's right?", admission);
            var flood = new DialogueNode(
                "We let river water into the workshops every morning. It ran out through a tunnel under the houses. " +
                "One morning the roof of that tunnel fell in. By the time they got the gate shut, we were climbing out through the windows.");
            offer.AddChoice("Why was the gate open?", flood);
            flood.AddChoice("And the water's still there?", new DialogueNode(
                "The gate keeps the river out. The rubble keeps the water in. My bedroom's down there. I used to sleep above the bakery."));
            flood.AddChoice("What happened to the money?", admission);
            var petition = new DialogueNode(_ =>
                "Vey looks up at the first bowl on the wall.\n" +
                "\"Wick's mother put me on her shoulders when the water came in. I was twelve. I remember pulling her hair. " +
                "She set me down on the stairs and went back to help at the wheel. " +
                "What do you want me to say to her son?\"");
            var signedPetition = new DialogueChoice("I signed Wick's petition. Will you read the accounts?", _ => petition,
                dm => dm.Initiater!.HasFlag(FlagKey.SignedFloodPetition, Program.WorldSoul.GetRoom(RoomKey.ThievesDen).Id)
                    && !dm.Initiater!.HasFlag(FlagKey.HeardAboutAda, Program.WorldSoul.GetRoom(RoomKey.ThievesDen).Id));
            offer.AddChoice(signedPetition);
            var ada = new DialogueNode(_ =>
                "Vey runs a finger along the edge of the table.\n" +
                "\"I've been buying things from him for twenty years. I don't think I've ever said his mother's name to him.\"\n" +
                "She tries it quietly.\n\"Ada.\"")
            {
                OnAfterEvent = dm => dm.Initiater!.AddFlag(new Flag(FlagKey.HeardAboutAda, Program.WorldSoul.GetRoom(RoomKey.ThievesDen).Id))
            };
            petition.AddChoice("Start with what you just told me.", ada);
            ada.AddChoice("And what about the accounts?", admission);
            ada.AddChoice("Tell him yourself.", new DialogueNode("I could do with a new quill. That'll get me as far as his counter."));
            petition.AddChoice("He wants to know where the money went.", admission);
            offer.AddChoice("I don't want a part in this.", new DialogueNode("A remarkably sound instinct."));
            var ten = new DialogueNode("That's what my father promised each family. Ten gold for holding a gate shut.");
            bargain.AddChoice("Why ten?", ten);
            ten.AddChoice("And this time you want me to keep my mouth shut.", new DialogueNode(
                "This time you can count the money yourself before you let go of the book."));
            var debt = new DialogueNode(_ =>
                "Vey turns the coin over with her thumb.\n\"And how would you choose which family gets paid?\"");
            ten.AddChoice("That's enough to pay one of the families.", debt);
            debt.AddChoice("You know their names. Pick one.", new DialogueNode(_ =>
                "Vey looks along the row of bowls. Her lips move as she reads the names.\n\"I always get as far as the second one.\""));
            debt.AddChoice("Is that why you'd rather pay me?", new DialogueNode("You, I can pay once and never have to look at again."));
            ten.AddChoice("I'll think about it.", new DialogueNode("Take your time. It's a family tradition."));
            bargain.AddChoice("I'll think about it.", new DialogueNode("Of course. That's how it starts."));

            static DialogueChoice BurnLedger(string text, bool acceptGold) => new DialogueChoice(text, dm =>
            {
                Character player = dm.Initiater!;
                Character vey = dm.SpeakingCharacter;
                if (!ThievesDen.ResolveLedger(player, FlagKey.LedgerBurned))
                    return new DialogueNode("No exchange today, then.");
                string action = acceptGold
                    ? $"Vey counts ten gold into {Helpers.FormatPossessive(player.Name)} hand. She feeds the book to a lamp, one page at a time."
                    : "Vey leaves the gold on the table and feeds the book to the lamp, one page at a time.";
                return new DialogueNode(_ => action + "\n" +
                    "\"Father made me count out the ransom. I was twelve. I remember being pleased I'd got the sums right.\"")
                {
                    OnAfterEvent = _ => ThievesDen.RevealFate(player, vey, FlagKey.LedgerBurned, acceptGold)
                };
            }, dm => dm.Initiater!.Inventory.Items.Any(i => i.Name == Names.FloodLedger));
            var burn = BurnLedger("Take Vey's offer and let her burn the ledger.", acceptGold: true);
            var binding = new DialogueNode(_ =>
                "Vey reaches for the red book, then draws her hand back.\n\"How far did you get?\"");
            DialogueNode confession = new DialogueNode(_ =>
                "Vey traces a line of small, careful letters with her finger.\n" +
                "\"That's my hand. My father paid my brother's ransom with the money he promised the families of the nine who drowned. " +
                "If Orren reads it he'll spend the rest of his life wishing we'd let them kill him.\"\n" +
                "She counts out ten gold.\n\"For the book. You can watch me burn it.\"\n" +
                "Her hand lingers on the last coin.\n\"Orren's in the bell loft, if you'd rather hear what he has to say.\"");
            binding.AddChoice("Open it at the last page.", confession);
            var handwriting = new DialogueNode(_ =>
                "Vey opens the book at the last page without looking for it.\n\"I used to practise my letters on the back of my father's receipts.\"");
            binding.AddChoice("Slide the book towards her. \"You show me.\"", handwriting);
            handwriting.AddChoice("You wrote this?", confession);
            handwriting.AddChoice("Take the book back.", new DialogueNode("Keep it dry."));
            binding.AddChoice("Put the book away. \"Perhaps another time.\"", new DialogueNode("Then keep it dry."));
            var showBook = new DialogueChoice("Show Vey the red ledger.", _ => binding,
                dm => !ThievesDen.KnowsFate(dm.Initiater!) &&
                    dm.Initiater!.Inventory.Items.Any(i => i.Name == Names.FloodLedger));
            var choice = new DialogueNode(_ =>
                "Vey pushes the coins a little closer.\n\"He'll read it out at supper. He'll get as far as his own name " +
                "and look up at me.\"\nShe draws her hand back.\n\"I've spent twenty years wondering what I'll say when he does.\"");
            confession.AddChoice("Let Orren decide what he can live with.", choice);
            confession.AddChoice("What would you have done in your father's place?", dilemma);
            dilemma.AddChoice("Let Orren hear the truth, then.", choice);
            dilemma.AddChoice("I'm keeping it for now.", new DialogueNode("Then keep it dry."));
            var kindness = new DialogueNode(_ =>
                "Vey looks down at the ledger.\n\"I should like to believe that.\"\n" +
                "She draws the nearest oil lamp towards her.\n" +
                "\"I'd rather he hated me for lying than hated himself for living.\"\n" +
                "She holds the last page just above the flame.");
            dilemma.AddChoice("Sometimes a lie is the last kindness we have left to give.", kindness);
            kindness.AddChoice(BurnLedger("[Let her burn it.]", acceptGold: false));
            kindness.AddChoice("No. Orren deserves to know.", choice);
            choice.AddChoice("Push the gold back. \"I'll take it to him.\"", new DialogueNode(_ =>
                "Vey nods. She leaves the gold where it is.\n\"Stay with him while he reads it. Please.\""));
            choice.AddChoice(burn);
            confession.AddChoice(burn);
            confession.AddChoice("I'm keeping it for now.", new DialogueNode("Then keep it dry."));
            foreach (var node in new[] { offer, families, flood, petition, ada, admission, protect, truth, bargain, lamp, ten, debt })
                node.AddChoice(showBook);
            var insight = new DialogueChoice("Why are you telling me where to find your brother? (Insight)", dm =>
            {
                Character player = dm.Initiater!;
                Character vey = dm.SpeakingCharacter;
                int dc = vey.GetPassiveDC(Skill.Deception);
                Roll roll = new Roll(player.GetModifer(Skill.Insight), RollType.SkillCheck, player);
                bool success = roll.GetSum() >= dc;
                _ = player.Soul.SendAsync($"You rolled {roll} (Insight vs DC {dc}) and {(success ? "succeeded" : "failed")}.");
                player.AddFlag(new Flag(FlagKey.QuestionedVeysOffer, vey.Id));

                var answer = success
                    ? new DialogueNode(_ =>
                        "Vey starts to smile. For a moment it looks as though she has an answer ready.\n" +
                        "\"Because I've had twenty years to decide what to do with that book.\"\n" +
                        "She slides a gold piece towards you.\n\"Perhaps you'll be quicker.\"")
                    : new DialogueNode("I like to know what a person's loyalty costs. Difficult to establish without a competing offer.");
                foreach (var reply in dm.CurrentNode.Choices.Where(dm.ChoiceIsValid))
                    answer.AddChoice(reply);
                return answer;
            }, dm => !dm.Initiater!.HasFlag(FlagKey.QuestionedVeysOffer, dm.SpeakingCharacter.Id));
            bargain.AddChoice(insight);
            lamp.AddChoice(insight);
            ten.AddChoice(insight);
            confession.AddChoice(insight);
            var returning = new DialogueNode(_ =>
                "Vey stops a spinning coin with the flat of her hand.\n\"Go on. I'm listening.\"");
            returning.AddChoice("That question about saving forty people. What happened?", offer);
            returning.AddChoice("I'm just passing through.", new DialogueNode("So you are."));
            returning.AddChoice(showBook);
            returning.AddChoice(signedPetition);
            var toll = new DialogueNode(_ =>
                "Vey lowers her cup.\n\"My what?\"");
            toll.AddChoice("Wick. At the bridge.", new DialogueNode(_ =>
                "Vey sighs.\n\"I abolished that toll six years ago. I pay that man to keep thieves out.\"\n" +
                "She looks around the table.\n\"Outsiders, I mean.\"")
            {
                OnAfterEvent = dm => dm.Initiater!.Flags.RemoveAll(f =>
                    f.Type == FlagKey.PaidWicksToll && f.PropId == Program.WorldSoul.GetRoom(RoomKey.ThievesDen).Id)
            });
            var reportToll = new DialogueChoice("Your toll collector charged me a penny.", _ => toll,
                dm => dm.Initiater!.HasFlag(FlagKey.PaidWicksToll, Program.WorldSoul.GetRoom(RoomKey.ThievesDen).Id));
            greeting.AddChoice(reportToll);
            returning.AddChoice(reportToll);
            var remember = new DialogueChoice("Vey, do you remember what happened to the ledger?", _ => new DialogueNode(dm =>
                dm.Initiater!.HasFlag(FlagKey.LedgerBurned, Program.WorldSoul.GetRoom(RoomKey.ThievesDen).Id)
                    ? "Vey rubs her thumb and forefinger together.\n\"I nearly kept the last page.\"\n" +
                      "She holds her fingers up to the light.\n\"I wanted to see how I used to write my name.\"\n" +
                      "A little ash falls onto the table.\n\"What a curious thing to remember.\""
                    : "\"I'd spent twenty years preparing for Orren to shout at me.\"\n" +
                      "She looks up towards the bell loft.\n\"He said I was only twelve.\"\n" +
                      "After a moment, she adds, \"But I was almost thirteen.\"")
            {
                OnAfterEvent = dm => dm.Initiater!.AddFlag(new Flag(FlagKey.AskedVeyToRemember, dm.SpeakingCharacter.Id))
            }, dm => ThievesDen.KnowsFate(dm.Initiater!) &&
                !dm.Initiater!.Flags.Any(f => f.Type == FlagKey.OrrenSupperPending) &&
                !dm.Initiater.HasFlag(FlagKey.AskedVeyToRemember, dm.SpeakingCharacter.Id));
            greeting.AddChoice(remember);
            returning.AddChoice(remember);
            greeting.OnAfterEvent = dm => dm.Initiater!.AddFlag(new Flag(FlagKey.CompletedIntroduction, dm.SpeakingCharacter.Id));
            greeting.OnBeforeEvent = dm =>
            {
                Character vey = dm.SpeakingCharacter;
                if (dm.Initiater!.HasFlag(FlagKey.CompletedIntroduction, vey.Id))
                    dm.CurrentNode = returning;
            };
            return greeting;
        }
    }
}
