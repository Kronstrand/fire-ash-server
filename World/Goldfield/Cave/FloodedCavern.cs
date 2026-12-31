using fire_ash_server.Enums;
using fire_ash_server.Props;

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

            row.CreateRespawningMonster(MonsterCreator.DrownedWheelman, 8, 16, 1, null);
            if (initProps)
                MonsterCreator.DrownedWheelman().GoToRoom(row);

            return row;
        }

        public static void AddExits(Room row, Room sluice)
        {
            row.AddExit(new Exit(
                "At the end of the walkway",
                "A wide doorway leads into the old waterworks. Rust streaks the massive stone blocks on either side.",
                sluice, $"{row.RoomKey}To{sluice.RoomKey}"));
        }
    }
}
