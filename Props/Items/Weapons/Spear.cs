using fire_ash_server.Enums;
using static fire_ash_server.Helpers;

namespace fire_ash_server.Props.Items.Weapons
{
    internal class Spear : Weapon
    {
        public Spear() { }

        public Spear(string name, string description) : base(name, description, new Die(1, 6), DamageType.Piercing, 1)
        {
            CarriableByInventorySlots = new ThreadSafeList<InventorySlot> { InventorySlot.MainHand };
        }

        public override void InitAttackDescriptions()
        {
            if (!GeneralAttackDescriptionsForType.ContainsKey(typeof(Spear)))
                GeneralAttackDescriptionsForType[typeof(Spear)] = new()
                {
                    (a, r, w) => $"{a} thrusts {w.Name} at {r}",
                    (a, r, w) => $"{a} steps in and drives the point of {w.Name} towards {r}",
                    (a, r, w) => $"{a} feints low with {w.Name}, then lunges at {r}",
                    (a, r, w) => $"{a} draws {w.Name} back to the hip and jabs at {r}",
                    (a, r, w) => $"{a} raises {w.Name} overhead and stabs down at {r}",
                    (a, r, w) => $"{a} gives ground, keeping the point of {w.Name} level with {r}, then strikes",
                    (a, r, w) => $"{a} grips {w.Name} near the butt and lunges at {r} from just within reach",
                    (a, r, w) => $"{a} traces a small circle with the tip of {w.Name} before stabbing at {r}",
                    (a, r, w) => $"{a} darts to one side and thrusts {w.Name} at {r} from an angle",
                    (a, r, w) => $"{a} tucks {w.Name} under one arm and charges at {r}",
                    (a, r, w) => $"{a} makes a short, sharp jab at {r} with {w.Name}",
                    (a, r, w) => $"{a} lets the point of {w.Name} dip, then drives it up at {r}",
                    (a, r, w) => $"{a} slides a hand up the shaft of {w.Name} for a close thrust at {r}",
                    (a, r, w) => $"{a} swings the butt of {w.Name} aside, bringing the point around in a stab at {r}",
                    (a, r, w) => $"{a} takes two quick steps and lunges at {r} with {w.Name}",
                    (a, r, w) => $"{a} holds {w.Name} almost still, then flicks the point at {r}",
                    (a, r, w) => $"{a} drops into a crouch and thrusts {w.Name} low at {r}",
                    (a, r, w) => $"{a} feints a high stab at {r}, then drives {w.Name} in low",
                    (a, r, w) => $"{a} pulls {w.Name} back as if to retreat, then springs forward at {r}",
                    (a, r, w) => $"{a} leans into a long, straight thrust at {r} with {w.Name}"
                };

            if (!HumanoidAttackDescriptionsForType.ContainsKey(typeof(Spear)))
                HumanoidAttackDescriptionsForType[typeof(Spear)] = new()
                {
                    (a, r, w) => $"{a} aims a quick jab with {w.Name} at {FormatPossessive(r)} ribs",
                    (a, r, w) => $"{a} levels {w.Name} at {FormatPossessive(r)} chest and lunges",
                    (a, r, w) => $"{a} feints at {FormatPossessive(r)} face, then dips {w.Name} towards the belly",
                    (a, r, w) => $"{a} ducks low and drives {w.Name} up towards {FormatPossessive(r)} chin",
                    (a, r, w) => $"{a} takes a half step forward and jabs {w.Name} at {FormatPossessive(r)} knee",
                    (a, r, w) => $"{a} brings {w.Name} up over one shoulder and stabs down at {FormatPossessive(r)} collarbone",
                    (a, r, w) => $"{a} flicks the tip of {w.Name} towards {FormatPossessive(r)} wrist",
                    (a, r, w) => $"{a} circles to the left and thrusts {w.Name} at {FormatPossessive(r)} side",
                    (a, r, w) => $"{a} aims the point of {w.Name} just below {FormatPossessive(r)} breastbone and strikes",
                    (a, r, w) => $"{a} steps wide and angles {w.Name} in towards {FormatPossessive(r)} thigh",
                    (a, r, w) => $"{a} draws {w.Name} back, then lunges for {FormatPossessive(r)} throat",
                    (a, r, w) => $"{a} snaps {w.Name} forward in a short thrust at {FormatPossessive(r)} forearm",
                    (a, r, w) => $"{a} drops to one knee and stabs at {FormatPossessive(r)} shin with {w.Name}",
                    (a, r, w) => $"{a} draws the point of {w.Name} across {FormatPossessive(r)} line of sight, then jabs low",
                    (a, r, w) => $"{a} steps in close and drives {w.Name} towards {FormatPossessive(r)} hip",
                    (a, r, w) => $"{a} sweeps {w.Name} low, then lifts the point in a thrust at {FormatPossessive(r)} stomach",
                    (a, r, w) => $"{a} makes a sudden overarm thrust with {w.Name} at {FormatPossessive(r)} shoulder",
                    (a, r, w) => $"{a} keeps {w.Name} low until the last instant, then jabs at {FormatPossessive(r)} face",
                    (a, r, w) => $"{a} lunges with {w.Name}, aiming just beneath {FormatPossessive(r)} arm",
                    (a, r, w) => $"{a} turns sideways and aims a long thrust with {w.Name} at {FormatPossessive(r)} midsection"
                };
        }
    }
}
