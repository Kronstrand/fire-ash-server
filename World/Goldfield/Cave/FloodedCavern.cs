using fire_ash_server.Enums;
using fire_ash_server.Props;
using fire_ash_server.Props.Items;
using fire_ash_server.Props.Items.Armoring;
using fire_ash_server.Props.Items.Weapons;

namespace fire_ash_server.World.Goldfield.Cave
{
    internal static class FloodedCavern
    {
        public static Room Create(bool initProps)
        {
            Room row = new Room(RoomKey.DrownedRow, "Flooded Cavern",
                "A narrow walkway cut into the cavern wall overlooks a drowned village. " +
                "Beyond the rusted railing, a dozen rooftops rise from a lake of still, black water. " +
                "Farther out, only the chimneys break the surface. " +
                "Just below the walkway, a wooden sign carved with a stretched hide hangs by one chain " +
                "from the eaves of a workshop. A draught knocks it gently against the wall.")
            { Light = Light.Darkness };

            var railing = new Item("Rusted Railing", "Along the edge of the walkway",
                "The iron is rough with rust except for two smooth patches on the top rail, " +
                "just far enough apart to rest your elbows on.", "drownedRow.railing");
            row.AddItem(railing);

            if (initProps)
            {
                var fen = new Character(Names.Fen,
                    "A woman in a sealskin apron has a dozen little pockets sewn into each sleeve. " +
                    "A brass badge on her apron reads 'Trade by favour of the Penny Court'.",
                    Kindred.Human, CreatureType.Humanoid, 10, 14, 12, 12, 13, 12,
                    "Fen lies in a scatter of brass buttons.")
                {
                    UniqueName = true, Gender = Gender.Female, Title = "Court Fence", HP = 15,
                    IsTrader = true, MinimumTradeReputation = Relationship.GoodStanding, TradeModifier = 0.15
                };
                fen.SetFaction(FactionKey.PennyCourt);
                fen.SetDialogue(DialogueKey.Fen);
                fen.AddFeat(FeatKey.MeleeAttack);
                fen.AddEquippedItem(InventorySlot.MainHand, WeaponList.StoneKnife());
                fen.AddToInventory(new Coins(15, 0));
                fen.AddToInventory(WeaponList.TribalShortBow());
                fen.AddToInventory(ConsumableList.BookOfStealth());
                fen.AddToInventory(ConsumableList.BookOfPickpocketing());
                fen.AddToInventory(new Armor("Penny Court Doublet",
                    "Overlapping strips of boiled leather line a dark wool doublet. A little pocket inside the collar " +
                    "is just big enough for a coin. Someone has already checked.", ac: 13, value: 25));
                fen.AddToInventory(ConsumableList.BearTrap());
                fen.AddToInventory(ConsumableList.BoneDust());
                fen.AddToInventory(ConsumableList.HealthPotion());
                fen.GoToRoom(row);
                fen.SetPost(railing);
            }

            return row;
        }

        public static void AddExits(Room row, Room sluice)
        {
            row.AddExit(new Exit(
                "At the end of the walkway",
                "A wide doorway leads into the old waterworks.",
                sluice, $"{row.RoomKey}To{sluice.RoomKey}"));
        }
    }
}
