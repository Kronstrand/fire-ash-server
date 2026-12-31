using fire_ash_server.Enums;
using fire_ash_server.Props;
using fire_ash_server.Props.Items;

namespace fire_ash_server.World.Goldfield.Town
{
    internal class GoldfieldInnUpperFloor
    {
        public static Room Create(Room goldfieldInn)
        {
            Room upperFloor = new Room(
                RoomKey.GoldfieldInnUpperFloor,
                "The Golden Hearth Inn, Upper Floor",
                "Hearth smoke has blackened the low rafters of this cramped guest room, making the corners seem deeper than they are. " +
                "A narrow bed, chipped washbasin, and small chest crowd the worn floorboards. A patched wool blanket carries the stubborn smell of damp and ash."
            );

            Item guestBed = new Item(
                "Narrow Bed",
                "Against the wall of the guest room",
                "A narrow wooden bed with a thin straw mattress and a patched wool blanket. The frame creaks when touched.",
                "goldfieldInn.upperFloorBed"
            );
            upperFloor.AddItem(guestBed);

            Item washbasin = new Item(
                "Chipped Washbasin",
                "Beside the narrow bed",
                "A shallow ceramic basin, chipped along the rim. A little gray water sits at the bottom, cold and faintly cloudy.",
                "goldfieldInn.upperFloorWashbasin"
            );
            upperFloor.AddItem(washbasin);

            Item chest = new Item(
                "Small Chest",
                "At the foot of the narrow bed",
                "A squat wooden chest with a warped lid and a rusted iron hasp. Its boards are scuffed from years of being dragged across the floor.",
                "goldfieldInn.upperFloorChest"
            );
            upperFloor.AddItem(chest);

            Exit staircaseDown = new Exit(
                "At the edge of the room",
                "An old wooden staircase descends to the common room, its middle steps bowed and polished smooth by years of use.",
                goldfieldInn,
                "GoldfieldInnStaircaseDown"
            );
            upperFloor.AddExit(staircaseDown);

            return upperFloor;
        }
    }
}
