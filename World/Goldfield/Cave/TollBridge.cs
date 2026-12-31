using fire_ash_server.Enums;
using fire_ash_server.Props;
using fire_ash_server.Props.Items;
using fire_ash_server.Props.Items.Armoring;

namespace fire_ash_server.World.Goldfield.Cave
{
    internal static class TollBridge
    {
        public static Room Create(bool initProps, Room gullet, Room den, Room river)
        {
            Room toll = new Room(RoomKey.PennyToll, "The Toll Bridge",
                "A wooden plank bridge, some twenty paces long, spans a deep cleft in the floor of a wide cavern. " +
                "Far below, a river roars between the rocks. At one end of the bridge, a wooden tollbooth stands in the mouth of a tunnel. " +
                "A sign hangs above the counter. A gap just wide enough for one person separates the counter from the rock wall.");

            toll.AddItem(new Item("Sign", "Above the tollbooth counter",
                "The tolls are chalked in two neat lines. A penny for a man, two for a horse. " +
                "A third line has been squeezed in underneath. 'Horse in a hat still two.'",
                "pennyToll.slate"));

            toll.AddExit(new Exit(
                "Across the cleft from the tollbooth",
                "A plank road runs from the bridge into a dark passage. A thin whistle rises and falls with the draught.",
                gullet, $"{toll.RoomKey}To{gullet.RoomKey}"));

            var booth = new Exit(
                "Past the tollbooth counter",
                "A short tunnel opens into a cavern lit by a hundred little lamps.",
                den, $"{toll.RoomKey}To{den.RoomKey}");
            booth.AddOnBeforeExitEvent(EventKey.WickGuardsCourt, false);
            toll.AddExit(booth);

            toll.AddExit(new Exit(
                "Beside the tollbooth",
                "Stone steps descend along the cavern wall to the bank of the river.",
                river, $"{toll.RoomKey}To{river.RoomKey}"));

            if (initProps)
            {
                Character wick = new Character("Wick",
                    "A thin man in a toll collector's coat wears a small brass padlock through one ear. His other ear is missing.",
                    Kindred.Human, CreatureType.Humanoid, 9, 14, 11, 12, 13, 14,
                    "Wick lies with one hand cupped for change.")
                { UniqueName = true, Gender = Gender.Male, Title = "Toll Collector", HP = 13, IsTrader = true, TradeModifier = 0.15 };
                wick.SetFaction(FactionKey.PennyCourt);
                wick.SetDialogue(DialogueKey.Wick);
                wick.AddFeat(FeatKey.MeleeAttack);
                wick.AddEquippedItem(InventorySlot.MainHand, WeaponList.StoneKnife());
                wick.AddEquippedItem(InventorySlot.Body, new Armor("Toll Collector's Coat",
                    "A long coat lined with overlapping patches of boiled leather. The cuffs are stained with copper from years of counting pennies.",
                    ac: 13, value: 20));
                wick.AddToInventory(new Coins(8, 3));
                wick.AddToInventory(new Item(Names.WicksPenny,
                    "A clipped copper penny, worn smooth at the edges. There is a little nick beside the king's nose.", 1)
                    { Sellable = false });
                wick.AddToInventory(WeaponList.Torch());
                wick.AddToInventory(ConsumableList.HealthPotion());
                wick.AddToInventory(ConsumableList.BearTrap());
                wick.GoToRoom(toll);
                wick.MoveToGroup(booth);
            }

            return toll;
        }
    }
}
