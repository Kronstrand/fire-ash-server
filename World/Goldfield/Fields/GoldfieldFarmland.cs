using fire_ash_server.Enums;
using fire_ash_server.Props;
using fire_ash_server.Props.Items;
using fire_ash_server.Props.Items.Armoring;
using fire_ash_server.World.Goldfield.Cave;
using fire_ash_server.World.Goldfield.Forest;
using static fire_ash_server.Helpers;

namespace fire_ash_server.World.Goldfield.Fields
{
    internal class GoldfieldFarmland
    {
        public static void AddGoldberryBush(Room room, bool initProps, Item bush)
        {
            bush.HoldsDescription = "tangled in the twisted branches of the";
            room.AddItem(bush);

            static Item NewBerry() => new Item(
                Names.Goldberry,
                "A small golden berry, firm and wrinkled, formed by cruel seasons.",
                0.3
            );
            // Saved bush contents are restored by LoadPersistedWorld.
            if (initProps)
            {
                for (int i = 0; i < 3; i++)
                    bush.AddItem(NewBerry());
            }

            DateTime nextBerryTime = DateTime.UtcNow.AddMinutes(Random.Shared.Next(5, 16));
            room.Update += () =>
            {
                if (DateTime.UtcNow < nextBerryTime)
                    return;

                if (bush.Items.Count(item => item.Name == Names.Goldberry) < 3)
                    bush.AddItem(NewBerry());

                nextBerryTime = DateTime.UtcNow.AddMinutes(Random.Shared.Next(5, 16));
            };
        }

        public static Room Create(bool initProps, Room goldfieldSquare)
        {
            Room goldfieldFarmland = new Room(
                RoomKey.GoldfieldFarmland,
                "Goldfield Farmland",
                "The fields stretch toward the horizon, but the wheat is blackened and tangled. " +
                "Goldberry bushes twist unnaturally, their leaves yellowed and rotting. A faint stench of decay drifts on the wind."
            );
            goldfieldSquare.Light = Light.Bright;

            Item wheatPatch = new Item(
                "Wheat Patch",
                "Across the field",
                "Tall stalks of wheat rise unevenly, blackened and tangled in places, twisted by neglect and harsh seasons.",
                "goldfieldFarmland.wheatPatch"
            );
            goldfieldFarmland.AddItem(wheatPatch);

            AddGoldberryBush(goldfieldFarmland, initProps, new Item(
                "Goldberry Bush",
                "Near the edge of the farmland",
                "A twisted bush with thick, tangled branches, its berries mottled and glistening with rot.",
                Ids.GoldberryBush
            ));

            Exit toSquareFromFarmland = new Exit(
                "A dirt path leads toward Goldfield, cobblestones faintly visible",
                "Beyond the path, the village square and its statue come into view.",
                goldfieldSquare,
                "GoldfieldFarmlandToSquare"
            );
            goldfieldFarmland.AddExit(toSquareFromFarmland);

            //cave
            Room cave = GoldfieldCave.Create(initProps, goldfieldFarmland);

            Exit toCave = new Exit(
                "At the foot of a low mound",
                "A cart track ends at the mouth of a small cave. The air smells of wet fur.",
                cave,
                "GoldfieldFarmlandToCave"
            );
            goldfieldFarmland.AddExit(toCave);

            //forest
            Room forestEdge = TwistedForestEdge.Create(initProps, goldfieldFarmland);

            Exit toForest = new Exit(
                "A twisted forest stretches ahead, dark and tangled",
                "A narrow path cuts through gnarled, clawing branches.",
                forestEdge,
                "GoldfieldFarmlandToForestEdge"
            );

            goldfieldFarmland.AddExit(toForest);

            //graveyard
            Room graveyard = GoldfieldGraveyard.Create(initProps, goldfieldFarmland);

            Exit toGraveyard = new Exit(
                "Beyond a broken stone fence",
                "A muddy trail leads toward an old graveyard swallowed by weeds.",
                graveyard,
                "GoldfieldFarmlandToGraveyard"
            );

            goldfieldFarmland.AddExit(toGraveyard);

            return goldfieldFarmland;
        }
    }
}
