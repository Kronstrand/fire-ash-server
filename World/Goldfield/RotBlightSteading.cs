using fire_ash_server.Enums;
using fire_ash_server.Props;
using fire_ash_server.Props.Items;
using fire_ash_server.Props.Items.Armoring;
using fire_ash_server.Props.Items.Weapons;

namespace fire_ash_server.World.Goldfield
{
    internal class RotBlightSteading
    {
        public static Room Create(bool initProps, Room shallows)
        {
            Room steading = new Room(
                RoomKey.RotBlightSteading,
                "The Rot-Blight Steading",
                "A fortified orc camp crouches along sluggish creek waters winding through mire, " +
                "built out of woven brambles and hides with a grim sort of domesticity. " +
                "Massive clay cauldrons sit over smoldering fires along the bank beyond the camp's walls, " +
                "sending up thick, choking plumes that mingle with damp mist rising from the dark waters. " +
                "The air is blisteringly hot, heavy with a suffocating, almost sweet reek of things rotting far too fast.");
            steading.Light = Light.Dim;

            Item clayVats = new Item(
                "Simmering Clay Vats",
                "Perched along the edge of the creekbed",
                "Massive earthen cauldrons sitting over smoldering fires. Inside, a miserable stew of blackened wheat, withered berries, and unidentifiable carcasses bubbles away, overflowing directly into the creek. It's an efficient, ugly operation.",
                Ids.ClayVats
            );
            steading.AddItem(clayVats);

            Room pulpit = BoneStrewnPulpit.Create(initProps, steading);

            Exit toPulpit = new Exit(
                "Uphill",
                "A crude, steep path beaten into the ridge leads up toward a windy pulpit clattering with bone ornaments.",
                pulpit,
                "RotBlightSteadingToPulpit"
            );
            steading.AddExit(toPulpit);

            Exit toShallows = new Exit(
               "Downstream",
               "The sluggish water creeps north, spreading into a stretch of steaming, shallow mire.",
               shallows,
               "RotBlightSteadingToShallows"
);
            steading.AddExit(toShallows);

            Room hollowTree = HollowTree.Create(initProps, steading);

            Exit toHollowTree = new Exit(
                "Upstream",
                "Beyond the camp, sluggish waters vanish into the enormous hollow trunk of a fallen tree.",
                hollowTree,
                "RotBlightSteadingToHollowedTree"
            );
            toHollowTree.State.IsOpen = false;
            toHollowTree.State.VisableClosedDiscription = "The entrance to the hollowed tree is bared by a locked iron gate.";
            steading.AddExit(toHollowTree);

            Room mill = MarrowMill.Create(initProps, steading);
            steading.AddExit(new Exit(
                "East of the vats",
                "A plank walk crosses a narrow millrace to a timber shed. A heavy thumping shakes the boards.",
                mill,
                "RotBlightSteadingToMarrowMill"));

            if (!initProps)
                return steading;

            Character rotMinderThrum = new Character(
                "Thrum",
                "Thrum is a hulking, grey-green orc whose massive frame is covered by a stained, scorched leather apron. " +
                "Deep scars cross his bare chest, and thick, blunt tusks protrude from his lower jaw. He carries himself " +
                "with a profound, sluggish exhaustion, looking entirely unmoved by the world around him.",
                Kindred.Orc,
                CreatureType.Humanoid,
                14, 8, 13, 9, 10, 8,
                "The corpse of Thrum lies sprawled here, heavy and entirely still. His large, scarred hands are open " +
                "and empty. Even in death, his face holds a flat, frozen expression of mild inconvenience."
            );

            rotMinderThrum.UniqueName = true;
            rotMinderThrum.Title = "Rot Minder";
            rotMinderThrum.HP = 21;
            rotMinderThrum.AddFeat(FeatKey.MeleeAttack);
            rotMinderThrum.Faction = Program.WorldSoul.GetFaction(FactionKey.KettleKeepers);
            rotMinderThrum.SetDialogue(DialogueKey.RotMinder);
            rotMinderThrum.AddEquippedItem(InventorySlot.MainHand, WeaponList.Machete());
            rotMinderThrum.AddToInventory(new Item(
                "Thrum's Pet Rock", 
                "A small, smooth grey rock that Thrum has inexplicably taken to caring for. " +
                "It has two tiny eyes painted on it and appears to be very well behaved.", 
                1));
            Item thrumsLunch = ConsumableList.Food("Thrum's Lunch");
            thrumsLunch.Description = "A dented iron lunchbox containing a surprisingly modest portion of food.";
            rotMinderThrum.AddToInventory(thrumsLunch);

            rotMinderThrum.GoToRoom(steading);
            rotMinderThrum.MoveToGroup(clayVats);

            Character grib = new Character(
                "Grib",
                "A bent copper nail pierces one of this wiry goblin's enormous ears. An oversized wicker basket " +
                "rides high on his back, its bottom patched with scraps of leather. His fingertips are stained " +
                "the deep yellow of crushed Goldberries.",
                Kindred.Goblin,
                CreatureType.Humanoid,
                8, 15, 10, 10, 11, 9,
                "Grib lies crumpled beneath his wicker basket. A bent copper nail glints against one long ear.");
            grib.UniqueName = true;
            grib.Title = "Kettle Runner";
            grib.HP = 9;
            grib.Faction = rotMinderThrum.Faction;
            grib.AddFeat(FeatKey.DualWield);
            grib.AddEquippedItem(InventorySlot.Body, new Armor(
                "Patched Leather Tunic",
                "A second layer of stiff leather covers the ribs. Someone has stitched a row of " +
                "small, tooth-shaped holes shut with waxed twine.",
                ac: 13, value: 15));
            grib.AddEquippedItem(InventorySlot.MainHand, WeaponList.Wolfsbane());
            grib.AddEquippedItem(InventorySlot.OffHand, new Dagger(
                "Small Picking Knife",
                "A short iron blade curves inward at the tip to catch a berry stem. " +
                "Goldberry juice has stained the grooves in the wooden handle yellow."));
            grib.SetDialogue(DialogueKey.KettleRunner);
            grib.BehaviorKey = BehaviorKey.KettleRunner;
            grib.NextAmbientAction = DateTime.UtcNow.AddMinutes(1);
            grib.GoToRoom(steading);
            grib.MoveToGroup(rotMinderThrum);

            Character nob = new Character(
                "Nob",
                "This squat goblin has a crooked nose and a single tusk that pokes out over his upper lip. " +
                "One ear turns towards the slightest rustle. The other is missing its top half.",
                Kindred.Goblin,
                CreatureType.Humanoid,
                11, 12, 10, 8, 12, 8,
                "Nob lies on his side, one small fist still clenched.");
            nob.UniqueName = true;
            nob.Title = "Kettle Guard";
            nob.HP = 8;
            nob.Faction = grib.Faction;
            nob.AddFeat(FeatKey.MeleeAttack);
            nob.AddEquippedItem(InventorySlot.Body, ArmorList.GuardHauberk());
            nob.AddEquippedItem(InventorySlot.MainHand, new Spear(
                "Crude Spear",
                "A flattened iron spike is lashed to a crooked ash shaft with strips of rawhide. " +
                "Two shallow notches mark the wood just below the binding."));
            nob.AddEquippedItem(InventorySlot.OffHand, ArmorList.WornWoodenShield());
            nob.BehaviorKey = BehaviorKey.KettleGuard;
            nob.LeaderId = grib.Id;
            nob.NextAmbientAction = DateTime.UtcNow;
            nob.GoToRoom(steading);
            nob.MoveToGroup(grib);

            return steading;
        }
    }
}
