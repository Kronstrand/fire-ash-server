using fire_ash_server.Enums;
using fire_ash_server.Props;
using fire_ash_server.Props.Items;
using fire_ash_server.Props.Items.Weapons;

namespace fire_ash_server.World.Goldfield.Cave
{
    internal static class BellLoft
    {
        public static Room Create(bool initProps)
        {
            Room loft = new Room(RoomKey.BellLoft, "The Bell Loft",
                "A wooden loft crowns a round stone tower. A great bronze bell hangs from a beam above the stairwell, " +
                "its rope dropping straight down the centre. A length of driftwood is wedged between two rafters above the bell. " +
                "One side of the loft opens onto a cavern of wooden houses. " +
                "Below the rooftops, rows of oil lamps light a long supper table.");

            Item bell = new Item("Widows' Bell", "Above the stairwell",
                $"Nine names are cut into the bronze rim. {ThievesDen.MemorialNames}. The last name has been traced so often the letters shine.",
                "bellLoft.bell");
            loft.AddItem(bell);

            if (initProps)
            {
                Character orren = new Character("Orren",
                    "A broad man with a bell ringer's shoulders wears a black band round his left sleeve. " +
                    "The last two fingers of his right hand are missing.",
                    Kindred.Human, CreatureType.Humanoid, 15, 9, 13, 10, 14, 10,
                    "Orren lies with his good hand pressed to his ear.")
                { UniqueName = true, Gender = Gender.Male, Title = "Bell Ringer", HP = 18 };
                orren.SetFaction(FactionKey.PennyCourt);
                orren.SetDialogue(DialogueKey.Orren);
                orren.AddFeat(FeatKey.MeleeAttack);
                orren.AddEquippedItem(InventorySlot.MainHand, WeaponList.RustedSword());
                orren.AddToInventory(NellsKnife());
                orren.GoToRoom(loft);
                orren.MoveToGroup(bell);
            }

            return loft;
        }

        internal static Dagger NellsKnife() => new Dagger(Names.NellsKnife,
            "A sailor's knife with a white bone handle. Nine little bells are stamped into the blade.")
        {
            CreatureTypeModifiers = { new CreatureTypeModifier(CreatureType.Undead, 1) }
        };

        public static void AddExits(Room loft, Room den, Room stairs)
        {
            loft.AddExit(new Exit(
                "On the side facing the houses",
                "Wooden stairs descend past a hundred little lamps to the supper table below.",
                den, $"{loft.RoomKey}To{den.RoomKey}"));

            loft.AddExit(new Exit(
                "Beside the bell",
                "A stone staircase winds down the inside of the tower. Far below, water roars against stone.",
                stairs, $"{loft.RoomKey}To{stairs.RoomKey}"));
        }
    }
}
