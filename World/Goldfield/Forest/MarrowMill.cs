using fire_ash_server.Enums;
using fire_ash_server.Props;
using fire_ash_server.Props.Items;
using fire_ash_server.Props.Items.Weapons;

namespace fire_ash_server.World.Goldfield.Forest
{
    internal static class MarrowMill
    {
        public static Room Create(bool initProps, Room steading)
        {
            Room mill = new Room(
                RoomKey.MarrowMill,
                "The Marrow Mill",
                "Half a waterwheel fills a gap in the west wall. Its axle runs the length of the shed " +
                "to a bone crusher bolted through the floorboards. Each heavy stroke shakes a little white " +
                "dust from the rafters onto rows of greasy sacks. The place smells of wet timber and hot marrow.");
            mill.Light = Light.Dim;

            mill.AddExit(new Exit(
                "Beside the waterwheel",
                "A plank walk spans the millrace to the west. Smoke from the steading's clay vats drifts across the boards.",
                steading,
                "MarrowMillToRotBlightSteading"));

            mill.AddItem(new Item(
                "Waterwheel",
                "In the west wall af the shed",
                "A dozen mismatched spade blades serve as paddles. Several still bear the same little " +
                "sheaf of wheat that Goldfield farmers burn into their tool handles.",
                "marrowMill.waterwheel"));

            Item crusher = new Item(
                "Bone Crusher",
                "At the east wall",
                "Two iron harrows mesh like jaws inside a stout oak casing. A split in the wood is just " +
                "wide enough to see the teeth bite through a shinbone. An iron plate is bolted across the " +
                "widest part of the split. Three small dents in the plate point outward, as if struck from inside.",
                "marrowMill.crusher");
            mill.AddItem(crusher);

            mill.AddItem(new Item(
                "Greasy Sacks",
                "Along the south wall",
                "The sacks are sorted by grade. Those marked FINE leak a soft, fatty powder. " +
                "Those marked COARSE bristle with splinters. A third row bears a single handwritten instruction. " +
                "RETURN TO GORG IF STILL MOVING.",
                "marrowMill.sacks"));

            static DateTime NextJam() => DateTime.UtcNow.AddMinutes(Random.Shared.Next(10, 31));
            DateTime nextJam = NextJam();
            mill.Update = () =>
            {
                if (DateTime.UtcNow < nextJam)
                    return;

                nextJam = NextJam();
                if (!mill.Characters.Any(c => !c.Soul.IsDaemon))
                    return;

                mill.BroadcastToSoulsInRoom(
                    "The crusher jams. The axle creaks under the strain. In the sudden quiet, three soft taps " +
                    "sound from inside the casing. Then the teeth wrench free with a crack.");
            };

            if (!initProps)
                return mill;

            Character miller = new Character(
                "Brakka",
                "Brakka is a broad orc with white dust settled deep in the creases of his face. " +
                "One ear is folded flat beneath a strip of stained linen. When someone speaks to him, " +
                "he leans in and watches their lips.",
                Kindred.Orc,
                CreatureType.Humanoid,
                15, 9, 13, 10, 11, 8,
                "Brakka lies still, one broad hand curled against his cheek. Bone dust fills the folds of his apron.");
            miller.UniqueName = true;
            miller.Title = "Marrow Miller";
            miller.HP = 18;
            miller.Faction = Program.WorldSoul.GetFaction(FactionKey.KettleKeepers);
            miller.AddFeat(FeatKey.MeleeAttack);
            miller.SetDialogue(DialogueKey.MarrowMiller);
            miller.AddEquippedItem(InventorySlot.MainHand, new Club(
                "Miller's Mallet",
                "A short oak mallet bound in iron. One face is worn hollow from hammering on bolt heads.",
                1.5));
            miller.GoToRoom(mill);
            miller.MoveToGroup(crusher);
            return mill;
        }
    }
}
