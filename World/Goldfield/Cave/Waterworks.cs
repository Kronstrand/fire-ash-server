using fire_ash_server.Enums;
using fire_ash_server.Props;
using fire_ash_server.Props.Items;

namespace fire_ash_server.World.Goldfield.Cave
{
    internal static class Waterworks
    {
        public static Room Create(Room river, Room row, Room stairs, Room accounts)
        {
            Room sluice = new Room(RoomKey.NinthSluice, "Old Waterworks",
                "Rust streaks the massive stone blocks that form the walls of this long hall. " +
                "A deep channel runs down the centre of the hall. Halfway along, a stone platform bridges the channel. " +
                "Beneath the platform, a solid iron sluice gate blocks the channel. " +
                "Two enormous rusted gears above the gate once raised it to let the river through. " +
                "River water pounds against one side of the gate. On the other, the water lies black and still.");

            Item gate = new Item("Iron Sluice Gate", "Below the platform",
                "The edges of the iron sluice gate sit in deep vertical grooves cut into the channel walls. " +
                "A brass plaque on the gate reads 'Workshop supply. Open two turns at dawn. Check outflow first.' " +
                "On the still side of the gate, stone steps descend to a submerged ledge. " +
                "A large iron handwheel is mounted on the wall just above the ledge, below the waterline. " +
                "The teeth of its catch have sheared off. A heavy chain binds the wheel to an iron ring set into the stone platform. " +
                "Nine frayed ropes are still knotted to the spokes.",
                "sluiceChamber.gate");
            sluice.AddItem(gate);

            sluice.AddExit(new Exit(
                "In the front wall",
                "An open doorway leads to stone steps that descend to the pebble bank beside the river.",
                river, $"{sluice.RoomKey}To{river.RoomKey}"));

            Exit exitToFloodedCavern = new Exit(
                "In the rear wall",
                "A wide doorway opens onto a narrow stone walkway overlooking a flooded cavern. The faint tapping of wood against stone echoes across the water.",
                row, $"{sluice.RoomKey}To{row.RoomKey}");
            sluice.AddExit(exitToFloodedCavern);

            sluice.AddExit(new Exit(
                "In the side wall",
                "A doorway opens into the base of a round tower. Stone steps wind up the inside wall and out of sight.",
                stairs, $"{sluice.RoomKey}To{stairs.RoomKey}"));

            sluice.AddExit(new Exit(
                "Beside the rear doorway",
                "A wooden door marked 'Overseer' stands open. An oak desk fills most of the little office beyond.",
                accounts, $"{sluice.RoomKey}To{accounts.RoomKey}"));

            sluice.CreateRespawningMonster(MonsterCreator.DrownedWheelman, 10, 20, 3, exitToFloodedCavern);

            return sluice;
        }
    }
}
