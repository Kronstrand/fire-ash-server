using fire_ash_server.Dialogue;
using fire_ash_server.Enums;
using fire_ash_server.Props;
using fire_ash_server.Props.Items;
using fire_ash_server.World.Goldfield;
using fire_ash_server.World.Goldfield.Cave;

namespace fire_ash_server.World
{
    internal static class OrrenDialogue
    {
        public static DialogueNode Greeting()
        {
            DialogueNode greeting = new DialogueNode(_ =>
                "Orren looks down at the long supper table, then turns to you.\n" +
                "\"How would you ask your little sister what became of ninety gold without making it sound like you think she stole it?\"");
            var suspicion = new DialogueNode(
                "Vey? No. She was twelve when it went missing. I think she's covering for our father.");
            var privateTalk = new DialogueNode(
                "I tried that this morning. Vey gave me the same answer our father used to give. " +
                "Tonight I'm asking her at supper, in front of the people he owed it to.");
            var doubts = new DialogueNode(_ =>
                "\"I always suspected he'd lost it at cards. Spent a good few years trying to find a man honest enough to admit he'd fleeced my father.\"\n" +
                "Orren looks down at the supper table.\n\"My sister Vey knows where it went. I'm sure of it.\"");
            var sympathy = new DialogueNode(_ =>
                "\"She was twenty. I still think of her as older than me.\"\n" +
                "He looks down at the supper table.\n\"My sister Vey still has me round for supper on Nell's birthday. " +
                "It's the one evening I don't ask her about the money.\"");
            var petition = new DialogueNode(
                "I wrote that petition. Asked Wick to take it round to the families. " +
                "He came back with thirty signatures and three little drawings of a pig. " +
                "All I wanted was for my sister Vey to read the accounts out loud.");
            var signedPetition = new DialogueChoice("I signed Wick's petition for the flood accounts.", _ => petition,
                dm => dm.Initiater!.HasFlag(FlagKey.SignedFloodPetition, Program.WorldSoul.GetRoom(RoomKey.ThievesDen).Id));

            var families = new DialogueNode("Father owed ten gold apiece to nine families. Mine was one of those families.");
            var flood = new DialogueNode(_ =>
                "Orren points to the last name on the bell.\n" +
                "\"Nell. My wife. She and eight others drowned holding the sluice gate shut. " +
                "Father promised he'd see to the families.\"");
            var excuse = new DialogueNode(
                "Said the river took it. I asked him where he'd kept it. He told me to go home.");
            greeting.AddChoice("Do you think she stole it?", suspicion);
            greeting.AddChoice("I'd ask her in private.", privateTalk);
            greeting.AddChoice("Whose money was it?", families);
            greeting.AddChoice(new DialogueChoice("You already know what happened to the money.", _ => new DialogueNode(_ =>
                "Orren looks down at his right hand.\n\"I do, don't I?\"\n" +
                "For a moment, he looks terribly tired.\n\"Would you mind not telling me again?\"")
            {
                OnAfterEvent = dm => dm.Initiater!.AddFlag(new Flag(FlagKey.AskedOrrenToRemember, dm.SpeakingCharacter.Id))
            }, dm => dm.Initiater!.HasFlag(FlagKey.LedgerExposed, Program.WorldSoul.GetRoom(RoomKey.ThievesDen).Id) &&
                !dm.Initiater!.HasFlag(FlagKey.AskedOrrenToRemember, dm.SpeakingCharacter.Id)));
            var evidence = new DialogueNode(
                "I asked her this morning where the money went. She gave me Father's answer, word for word. " +
                "Even called it 'a most unfortunate loss'. Vey only talks like that when she's hiding something.");
            suspicion.AddChoice("What makes you think that?", evidence);
            evidence.AddChoice("Who was the money meant for?", families);
            evidence.AddChoice("How did your father say he lost it?", excuse);
            suspicion.AddChoice("Who was the money meant for?", families);
            privateTalk.AddChoice("Who did he owe it to?", families);
            privateTalk.AddChoice("Sounds like you've made up your mind. Good luck.", new DialogueNode(
                "Thanks. I might wait till she's put her knife down."));
            families.AddChoice("What did he owe your family for?", flood);
            families.AddChoice("What did your father say happened to the money?", excuse);
            flood.AddChoice("What happened when you asked him for it?", excuse);
            excuse.AddChoice("Where do you think it went?", doubts);
            flood.AddChoice("I'm sorry about your wife.", sympathy);
            flood.AddChoice(signedPetition);

            const string ledger =
                "The overseer kept the accounts in a red ledger. I want to read it to the families at supper.\"\n" +
                "Orren takes hold of the bell rope.\n" +
                "\"Funny thing. If the river took the money, why would Vey tell me I wouldn't have the stomach to stand up and read it?\"";
            var asked = new DialogueNode(_ =>
                "\"She says the river took it. Same as Father. " + ledger);
            excuse.AddChoice("What does your sister say?", asked);
            var plan = new DialogueNode(_ => "\"" + ledger);
            var resolve = new DialogueNode("Then I'll sit on the floor and finish reading it.");
            var memory = new DialogueNode("")
            {
                OnAfterEvent = dm =>
                {
                    Character player = dm.Initiater!;
                    bool exposed = player.HasFlag(FlagKey.LedgerExposed, Program.WorldSoul.GetRoom(RoomKey.ThievesDen).Id);
                    _ = player.Soul.SendAsync(exposed
                        ? "Orren looks at his right hand.\n\"Vey told me at supper. She counted it all herself.\"\n" +
                          "He looks down at the empty benches.\n\"I haven't rung for supper yet, have I?\""
                        : "Orren picks a scrap of red oilskin from between the boards. It crumbles into ash.\n" +
                          "\"I know that binding. What was I going to ask you?\"");
                }
            };
            foreach (var node in new[] { doubts, sympathy, petition })
            {
                node.AddChoice("What does Vey say happened to the money?", asked);
                node.AddChoice("How do you intend to find out where it went?", plan);
            }
            foreach (var node in new[] { asked, plan })
            {
                node.OnBeforeEvent = dm =>
                {
                    if (ThievesDen.KnowsFate(dm.Initiater!))
                        dm.CurrentNode = memory;
                };
            }

            var directions = new DialogueChoice("Where can I find the red ledger?", _ => new DialogueNode(
                "Take the winding stairs down to the waterworks. Look for the door marked 'Overseer'. " +
                "Mind the drowned men by the wheel."),
                dm => !dm.Initiater!.Inventory.Items.Any(i => i.Name == Names.FloodLedger));
            var supper = Supper();
            var expose = new DialogueChoice("Give Orren the red ledger to read to the Court.", dm =>
            {
                Character player = dm.Initiater!;
                Character orren = dm.SpeakingCharacter;
                if (!ThievesDen.ResolveLedger(player, FlagKey.LedgerExposed))
                    return new DialogueNode("We'd best leave it for now.");
                player.AddFlag(new Flag(FlagKey.OrrenSupperPending, orren.Id));
                orren.BroadcastToSoulsInRoom(
                    "Orren reads the last page twice. He sits down on the boards.\n" +
                    "\"Well. That explains where it went.\"\n" +
                    "He looks down at the supper table.\n\"I think I'll ask Vey one last time.\"\n" +
                    "He gets to his feet and pulls the bell rope.\n\"Court to supper!\"");
                return supper;
            }, dm => !ThievesDen.KnowsFate(dm.Initiater!) && dm.Initiater!.Inventory.Items.Any(i => i.Name == Names.FloodLedger));
            var decline = new DialogueNode("Perhaps. I'd still like to know.");
            foreach (var node in new[] { asked, plan, resolve })
            {
                if (node != resolve)
                    node.AddChoice("What if she's right?", resolve);
                node.AddChoice(directions);
                node.AddChoice(expose);
                node.AddChoice("Perhaps some things are better left alone.", decline);
            }

            var returning = new DialogueNode(_ =>
                "Orren rubs his thumb over the last name on the bell.\n\"Nell. You can barely feel the letters now.\"");
            var names = new DialogueNode(_ =>
                "\"The other eight who drowned with Nell. We had their names cut into the bell so nobody would forget what they did.\"\n" +
                "He runs his thumb over the worn letters again.\n\"Seems we'll have to get it done again.\"");
            var wheel = new DialogueNode(
                "When the river flooded the workshops, they hauled the sluice gate shut. The catch was broken. " +
                "They held the wheel long enough for forty people to get out.");
            var unpaid = new DialogueNode(
                "Father promised them ten gold apiece. Ninety gold in all. Nell was my wife, so I went to collect her mother's share.");
            names.AddChoice("What did they do?", wheel);
            names.AddChoice("What became of their families?", unpaid);
            wheel.AddChoice("What became of their families?", unpaid);
            unpaid.AddChoice("What did your father say?", excuse);
            unpaid.AddChoice(signedPetition);
            var nell = new DialogueNode(_ =>
                "\"My wife. She drowned at the sluice gate while I was being held for ransom.\"\n" +
                "He draws his right hand into his sleeve.\n" +
                "\"When they brought me home, her mother was waiting for me. I knew as soon as I saw her.\"");
            nell.AddChoice("I'm sorry, Orren.", sympathy);
            wheel.AddChoice("Tell me about Nell.", nell);
            nell.AddChoice("Sit with him a while.", new DialogueNode(_ =>
                "Orren shifts over to make room. For a long while the only sound is the creak of the beam above the bell."));
            var book = new DialogueNode(
                "I'd read it aloud at supper. My sister Vey can tell me the river took the money as often as she likes. " +
                "I'd like to hear her explain it to the families.");
            book.AddChoice(expose);
            book.AddChoice("I need to think about it.", new DialogueNode("I've had twenty years. I suppose you can have a minute."));
            var showBook = new DialogueChoice("I found the red ledger. What would you do with it?", _ => book,
                dm => expose.IsValid(dm));
            flood.AddChoice(showBook);
            unpaid.AddChoice(showBook);

            returning.AddChoice("Tell me about Nell.", nell);
            returning.AddChoice("Whose are the other names?", names);
            returning.AddChoice(new DialogueChoice("I signed Wick's petition.", _ => petition, signedPetition.IsValid), asLastChoice: true);
            returning.AddChoice(new DialogueChoice("I found the red ledger.", _ => book, showBook.IsValid), asLastChoice: true);
            returning.AddChoice("I'll leave you to it.", new DialogueNode("Mind the loose board."));
            greeting.OnAfterEvent = dm => dm.Initiater!.AddFlag(new Flag(FlagKey.CompletedIntroduction, dm.SpeakingCharacter.Id));
            greeting.OnBeforeEvent = dm =>
            {
                Character orren = dm.SpeakingCharacter;
                if (dm.Initiater!.HasFlag(FlagKey.OrrenSupperPending, orren.Id))
                    dm.CurrentNode = supper;
                else if (dm.Initiater.HasFlag(FlagKey.CompletedIntroduction, orren.Id))
                    dm.CurrentNode = returning;
            };
            return greeting;
        }

        private static DialogueNode Supper()
        {
            // Only the player who handed over the ledger sees the Court at supper.
            static DialogueNode Scene(string text, bool last = false) => new DialogueNode("")
            {
                OnAfterEvent = dm =>
                {
                    Character player = dm.Initiater!;
                    _ = player.Soul.SendAsync(text);
                    if (!last)
                        return;

                    player.Flags.RemoveAll(f => f.Type == FlagKey.OrrenSupperPending && f.PropId == dm.SpeakingCharacter.Id);
                    ThievesDen.RevealFate(player, dm.SpeakingCharacter, FlagKey.LedgerExposed);
                }
            };

            var reading = Scene(
                "The bell is still ringing. Somehow you're standing beside Orren at the head of the supper table.\n" +
                "\"Vey, what happened to the ninety gold?\"\n" +
                "\"Orren, we've been through this. The river...\"\n" +
                "Orren lays the red ledger on the table. Vey falls silent.\n\n" +
                "\"My sister wrote this when she was twelve.\"\nHe reads aloud.\n" +
                "\"Father had me count out the money for the families. I made nine little piles of ten. I counted each one twice.\"\n" +
                "Vey slowly rises from her chair.\n" +
                "\"Father tipped all nine piles into one bag and paid the men who had kidnapped my brother Orren.\"\n\n" +
                "He looks up at his sister.\n\"I can finish it for you,\" she says.\n" +
                "\"Sit down, Vey.\"\nShe does.\n\n" +
                "Orren closes the book.\n\"Twenty years I've spent trying to find out who took that money. And it was me.\"\n" +
                "\"You didn't take anything,\" Vey says.\n" +
                "\"When we buried my wife, Nell, I promised her mother I'd get her what she was owed.\"\n" +
                "\"I remember.\"\n\"You were standing right beside me.\"\nVey lowers her eyes.");

            const string ending =
                "\n\nFor a while, neither of them speaks.\n" +
                "\"They sent Father two of your fingers,\" Vey says.\n" +
                "Orren looks down at his right hand.\n" +
                "\"He wouldn't let me see them. I saw them anyway.\"\n" +
                "She steps down from her chair.\n" +
                "\"I remember thinking how fortunate we were that we had exactly ninety gold.\"\n" +
                "Her voice falters.\n\"I was so pleased with myself for counting it right.\"\n\n" +
                "Orren looks at his little sister.\n\"Vey... You were only twelve.\"";
            reading.AddChoice("She was a child, Orren. Your father made that choice.", Scene(
                "\"I know how old she was.\"\nHe turns to his sister.\n" +
                "\"How old were you this morning, Vey? When you told me the river took it?\"" + ending, last: true));
            reading.AddChoice("Why did you let him go on believing it, Vey?", Scene(
                "\"Because I knew what he'd do.\"\nVey points to the nine bowls on the wall.\n" +
                "\"He'd go round to every one of those houses and ask if they'd sooner have had the ten gold.\"\n" +
                "Orren opens his mouth, then shuts it.\n" +
                "\"I know you, love,\" she says. \"You'd start tonight.\"" + ending, last: true));
            reading.AddChoice("Stay quiet beside Orren.", Scene(
                "\"Would you have paid them?\" Orren asks.\n" +
                "\"The men who took you?\"\nVey doesn't hesitate.\n\"Every last coin.\"" + ending, last: true));
            return reading;
        }
    }
}
