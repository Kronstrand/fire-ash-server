using fire_ash_server.Enums;
using fire_ash_server.Props;
using fire_ash_server.Props.Items;

namespace fire_ash_server.World.Goldfield.Cave
{
    internal static class GoldfieldCave
    {
        public static Room Create(bool initProps, Room goldfieldFarmland)
        {
            Room goldfieldCave = new Room(
                RoomKey.GoldfieldCave,
                "Small Cave",
                "Daylight reaches halfway across this small cave. Wolf tracks crisscross the clay " +
                "between a low shelf of rock along one wall and a deep recess in the back wall."
            );

            Item bonePile = new Item(
                "Pile of Bones",
                "In the recess at the back of the cave",
                "A heap of bones lies on the clay. The larger ones have been cracked open and licked clean.",
                "goldfieldCave.bonePile"
            );
            bonePile.Light = Light.Darkness;
            bonePile.DynamicDescription = true;
            bonePile.DarknessOverride = true;
            goldfieldCave.AddItem(bonePile);

            Item locker = new Item("Lamp Locker", "Just inside the cave mouth",
                "A dented tin locker is bolted to the rock. A penny-sized circle of green tarnish marks the latch.",
                "thievesGullet.locker") { DynamicDescription = true, HoldsDescription = "inside the" };
            goldfieldCave.AddItem(locker);

            // Older worlds have a save for the cave but no occupants or loot for this branch yet.
            bool initDen = initProps || !File.Exists(Path.Combine(Program.SaveFolder, $"{ThievesDen.DenName}_characters.json"));
            if (initDen)
            {
                locker.AddItem(WeaponList.Torch());
                locker.AddItem(new Item(Names.CopperPenny,
                    "A small copper coin, green around the edges. A king's worn profile is just visible on one face.", 1)
                    { Sellable = false });
            }

            Room gullet = WhistlingPassage.Create();
            Room den = ThievesDen.Create(initDen);
            Room river = UndergroundRiver.Create();
            Room toll = TollBridge.Create(initDen, gullet, den, river);
            Room loft = BellLoft.Create(initDen);
            Room row = FloodedCavern.Create(initDen);
            Room sluice = Waterworks.Create();
            Room stairs = WindingStaircase.Create();
            Room accounts = OverseersOffice.Create(initDen);

            WhistlingPassage.AddExits(gullet, goldfieldCave, toll);
            ThievesDen.AddExits(den, toll, loft);
            BellLoft.AddExits(loft, den, stairs);
            UndergroundRiver.AddExits(river, toll, sluice);
            Waterworks.AddExits(sluice, river, row, stairs, accounts);
            WindingStaircase.AddExits(stairs, sluice, loft);
            FloodedCavern.AddExits(row, sluice);
            OverseersOffice.AddExits(accounts, sluice);

            goldfieldCave.AddExit(new Exit(
                "Beneath a low shelf of rock",
                "Steps worn into the clay lead down a narrow passage. A thin whistle rises from below.",
                gullet, $"{goldfieldCave.RoomKey}To{gullet.RoomKey}")
            {
                Light = Light.Darkness,
                DarknessOverride = true,
                DynamicDescription = true
            });

            Exit toFarmland = new Exit(
                "Outside the cave mouth",
                "A cart track winds through the wheat fields of Goldfield Farmland.",
                goldfieldFarmland,
                "GoldfieldCaveToFarmland"
            );
            goldfieldCave.AddExit(toFarmland);

            //goldfieldCave.CreateRespawningMonster(MonsterCreator.Wolf, 5, 17, 1, null);

            return goldfieldCave;
        }
    }
}
