using fire_ash_server.Enums;
using fire_ash_server.Props;
using fire_ash_server.Props.Items;
using fire_ash_server.Props.Items.Weapons;

namespace fire_ash_server.World.Goldfield.Forest
{
    internal class Shallows
    {
        public static Room Create(bool initProps, Room forestCreekCrossing)
        {
            Room shallows = new Room(
                RoomKey.Shallows,
                "The Shallows",
                "The water spreads into a wide stretch of steaming shallows where sluggish waters weave between patches of mire. " +
                "A row of splintered wooden stakes juts from the saturated ground, hung with sagging, unidentifiable hides and small, " +
                "ruined trinkets left behind like desperate bargains."
            );

            shallows.Light = Light.Dim;

            Item greasyShallows = new Item(
                "Greasy Shallows",
                "Swirling lazily near the muddy banks",
                "Thick ribbons of dark, stagnant scum drift aimlessly, " +
                "snaking around half-submerged bundles of bone and faded cloth. " +
                "Beneath the surface, strands of foul fungal growth sway back and forth like hair caught in a drain.",
                "shallows.greasyShallows"
            );
            shallows.AddItem(greasyShallows);

            // Exit heading south toward the bridge crossing
            Exit toCrossing = new Exit(
                "Following the bank downstream",
                "The muddy ground rises, leading toward the wooden bridge.",
                forestCreekCrossing,
                "ShallowsToForestCreekCrossing"
            );
            shallows.AddExit(toCrossing);

            Room steading = RotBlightSteading.Create(initProps, shallows);

            Exit toSteading = new Exit(
            "Upstream",
            "Smoke drifts across the water from massive clay cauldrons simmering along the bank, in front of looming timber walls.",
            steading,
            "ShallowsToRotBlightSteading"
        );
            toSteading.AddOnBeforeExitEvent(EventKey.GuardEntrance, false);
            shallows.AddExit(toSteading);

            if (!initProps)
                return shallows;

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
            nob.Faction = Program.WorldSoul.GetFaction(FactionKey.KettleKeepers);
            nob.AddFeat(FeatKey.MeleeAttack);
            nob.AddEquippedItem(InventorySlot.Body, ArmorList.GuardHauberk());
            nob.AddEquippedItem(InventorySlot.MainHand, new Spear(
                "Crude Spear",
                "A flattened iron spike is lashed to a crooked ash shaft with strips of rawhide. " +
                "Two shallow notches mark the wood just below the binding."));
            nob.AddEquippedItem(InventorySlot.OffHand, ArmorList.WornWoodenShield());
            nob.BehaviorKey = BehaviorKey.KettleGuard;
            nob.NextAmbientAction = DateTime.UtcNow;
            nob.GoToRoom(shallows);
            nob.MoveToGroup(toSteading);

            return shallows;
        }
    }
}
