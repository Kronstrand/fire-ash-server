using fire_ash_server.Enums;
using fire_ash_server.Props;
using fire_ash_server.Props.Items;
using fire_ash_server.Props.Items.Armoring;
using fire_ash_server.Props.Items.Weapons;

namespace fire_ash_server.World.Goldfield.Cave
{
    internal static class ThievesDen
    {
        internal const string DenName = "The Den of a Hundred Lights";
        internal const string MemorialNames = "Ada, Bram, Cora, Edric, Hester, Jory, Linn, Tobin and Nell";

        public static Room Create(bool initProps)
        {
            Room den = new Room(RoomKey.ThievesDen, DenName,
                "Wooden houses line the curved wall of a vast cavern. Thick posts support a second row above their roofs. " +
                "A hundred little oil lamps hang along the walkway that joins the upper houses. " +
                "A long supper table stands in the middle of the cavern, with benches down both sides. " +
                "High above the table, a dark waterline runs around the cavern wall. " +
                "Nine wooden bowls hang in a row on the wall behind the table. Each bears a different name. " +
                "Beneath them, someone has carved the words 'For those who held the gate.'");

            Item chair = new Item("High Chair", "At the head of the table",
                "A child's high chair has been nailed on top of a strongbox. Its footrest bears the knife marks of several generations of short rulers.",
                "thievesDen.chair") { DynamicDescription = true };
            den.AddItem(chair);

            Item bowls = new Item("Nine Wooden Bowls", "On the wall behind the table",
                $"Each bowl hangs from an iron nail, its base facing out. From left to right, the names read {MemorialNames}. " +
                "Beneath the row, cut deep into the stone, are the words 'For those who held the gate.'",
                "thievesDen.memorialBowls");
            den.AddItem(bowls);

            if (initProps)
            {
                Character vey = new Character("Vey",
                    "A woman in her thirties wears a circlet of clipped copper pennies. A pale seam runs from one corner of her mouth to her ear. " +
                    "When she smiles, that side gets there first.",
                    Kindred.Human, CreatureType.Humanoid, 12, 16, 13, 15, 11, 16,
                    "Vey lies on her side. The little pennies of her crown have come loose.")
                { UniqueName = true, Gender = Gender.Female, Title = "Princess of Thieves", HP = 24 };
                vey.SetFaction(FactionKey.PennyCourt);
                vey.SetDialogue(DialogueKey.Vey);
                vey.AddFeat(FeatKey.MeleeAttack);
                vey.AddFeat(FeatKey.DualWield);
                vey.AddEquippedItem(InventorySlot.MainHand, WeaponList.ShortSword());
                vey.AddEquippedItem(InventorySlot.OffHand, new Dagger("Small Change",
                    "A penny has been hammered flat around the tang of this narrow blade."));
                vey.AddEquippedItem(InventorySlot.Body, ArmorList.GuardLeather());
                vey.AddToInventory(new Coins(12, 0));
                vey.GoToRoom(den);
                vey.MoveToGroup(chair);

                var fen = new Character(Names.Fen,
                    "A woman in a sealskin apron has a dozen little pockets sewn into each sleeve. " +
                    "A brass badge on her apron reads 'Trade by favour of the Penny Court'.",
                    Kindred.Human, CreatureType.Humanoid, 10, 14, 12, 12, 13, 12,
                    "Fen lies in a scatter of brass buttons.")
                {
                    UniqueName = true, Gender = Gender.Female, Title = "Court Fence", HP = 15,
                    IsTrader = true, MinimumTradeReputation = 4, TradeModifier = 0.15
                };
                fen.SetFaction(FactionKey.PennyCourt);
                fen.AddFeat(FeatKey.MeleeAttack);
                fen.AddEquippedItem(InventorySlot.MainHand, WeaponList.StoneKnife());
                fen.AddToInventory(new Coins(15, 0));
                fen.AddToInventory(WeaponList.TribalShortBow());
                fen.AddToInventory(new Armor("Penny Court Doublet",
                    "Overlapping strips of boiled leather line a dark wool doublet. A little pocket inside the collar " +
                    "is just big enough for a coin. Someone has already checked.", ac: 13, value: 25));
                fen.AddToInventory(ConsumableList.BearTrap());
                fen.AddToInventory(ConsumableList.BoneDust());
                fen.AddToInventory(ConsumableList.HealthPotion());
                fen.GoToRoom(den);
                fen.MoveToGroup(bowls);
            }

            return den;
        }

        public static void AddExits(Room den, Room toll, Room loft)
        {
            den.AddExit(new Exit(
                "Between two wooden houses",
                "A short tunnel leads through a tollbooth onto a wooden bridge.",
                toll, $"{den.RoomKey}To{toll.RoomKey}"));

            den.AddExit(new Exit(
                "Along the cavern wall",
                "A stone tower rises through a gap in the floor. Wooden stairs climb to its bell loft.",
                loft, $"{den.RoomKey}To{loft.RoomKey}"));
        }

        public static bool KnowsFate(Character player)
        {
            string court = Program.WorldSoul.GetRoom(RoomKey.ThievesDen).Id;
            return player.HasFlag(FlagKey.LedgerBurned, court) || player.HasFlag(FlagKey.LedgerExposed, court);
        }

        public static void ReturnLedger(Character player, Item book)
        {
            player.LookBackFromItem(book);
            Room office = Program.WorldSoul.GetRoom(RoomKey.SunkenCountingHouse);
            office.Items.Single(i => i.Id == "sunkenCountingHouse.desk").AddItem(book);
        }

        public static bool ResolveLedger(Character player, FlagKey outcome)
        {
            Room court = Program.WorldSoul.GetRoom(RoomKey.ThievesDen);
            lock (Character.TradeLock)
            {
                Item? book = player.Inventory.Items.FirstOrDefault(i => i.Name == Names.FloodLedger);
                if (book == null || KnowsFate(player))
                    return false;

                player.AddFeat(outcome == FlagKey.LedgerBurned ? FeatKey.PrincessesFavour : FeatKey.EchoOfTheNinthBell);
                ReturnLedger(player, book);
                player.AddFlag(new Flag(outcome, court.Id));
            }

            player.Flags.RemoveAll(f => f.PropId == court.Id &&
                f.Type is FlagKey.SignedFloodPetition or FlagKey.PaidWicksToll or FlagKey.HeardAboutAda);
            foreach (Character npc in Program.WorldSoul.Rooms.Values.SelectMany(room => room.Characters))
            {
                if (npc.GetDialogueKey() is not (DialogueKey.Wick or DialogueKey.Vey or DialogueKey.Orren))
                    continue;
                player.Flags.RemoveAll(f => f.PropId == npc.Id &&
                    f.Type is FlagKey.CompletedIntroduction or FlagKey.QuestionedVeysOffer
                        or FlagKey.SeenFloodPetition or FlagKey.WickRefusedToShowPetition or FlagKey.ToldWickAboutAda);
            }
            return true;
        }

        public static void RevealFate(Character player, Character recipient, FlagKey outcome)
        {
            string vision = outcome == FlagKey.LedgerBurned
                ? "The last page curls in the flame. You smell wet paper. One by one the lamps go out.\n" +
                  "In the high chair sits a skeleton. A circlet of clipped pennies hangs round its neck."
                : "A second bell answers from deep under water. You're back in the loft. Orren grips the rope.\n" +
                  "\"That's our bell. I remember it coming down.\"\nThe beam splits above him.";
            _ = player.Soul.SendAsync(vision + "\n\n" +
                "You see the waterworks below. The river is in full flood. A figure dives from the platform. " +
                "Under the black water, two hands slip the chain off the wheel and turn it. The iron gate rises.\n" +
                "Water pours up the tower stairs. The lamps go under. A log smashes into the rafters of the bell loft.\n\n" +
                (outcome == FlagKey.LedgerBurned
                    ? "The lamps flicker back to life. Vey spins a gold piece down the table. Her eyes stay on you.\n"
                    : "The beam is whole again. Orren leans out of the loft, rehearsing his question for Vey.\n") +
                "Twenty years after the nine died, the river came for the rest of the Penny Court. " +
                "The dead are living the last hours before that second flood, over and over.");
            bool burned = outcome == FlagKey.LedgerBurned;
            string feat = Helpers.Description(burned ? FeatKey.PrincessesFavour : FeatKey.EchoOfTheNinthBell);
            _ = player.Soul.SendAsync((burned
                ? "You open your hand. Ten small copper pennies lie in your palm, green with age.\n" +
                  "As you watch, they crumble into dust.\n\nSome secrets are worth more than gold."
                : "Sometimes, just before danger strikes, you hear a distant bell.") +
                "\nPermanent feat gained: " + Feats.DescribeSkills(feat));
            recipient.ModifyPersonalRelationshipAndBroadcast(player, 3);
            player.ModifyRelationshipTo(recipient, 1);

            Faction drowned = Faction.Get(FactionKey.Drowned);
            Relationship? standing = Relationship.Get(player.Faction, drowned);
            if (standing?.IsHostile() == true)
            {
                standing.Value = 0;
                player.CurrentRoom.BroadcastToSoulsInRoom(
                    $"{Helpers.FormatPossessive(player.Name)} reputation with {drowned.Name} improves to neutral.");
            }
        }
    }
}
