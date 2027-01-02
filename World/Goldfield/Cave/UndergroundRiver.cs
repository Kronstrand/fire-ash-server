using fire_ash_server.Abstract_Entities;
using fire_ash_server.Enums;
using fire_ash_server.Moves;
using fire_ash_server.Props;
using fire_ash_server.Props.Items;

namespace fire_ash_server.World.Goldfield.Cave
{
    internal static class UndergroundRiver
    {
        private const int OfferingCost = 1;
        private const string Blessing = "blessed by Nim";
        private const string Curse = "cursed by Nim";
        private const string Rejection = "rejected by Nim";

        private static bool HasNimEffect(Character player) =>
            player.BuffDebuffs.Any(b => b.Name is Blessing or Curse or Rejection);

        public static Room Create(bool initProps)
        {
            Room river = new Room(RoomKey.UndergroundRiver, "Underground River",
                "A narrow bank of smooth grey pebbles lies between the river and the cavern wall. " +
                "High overhead, thin strips of light show between the planks of a bridge. " +
                "A small shrine is cut into the cavern wall. A hooded man carved from the rock kneels inside, one palm held out. " +
                "A broken oar turns slowly in an eddy where a channel branches off the river. " +
                "The channel runs beneath an old waterworks, a long building of massive stone blocks streaked with rust. " +
                "A round stone tower rises from one side of the building and disappears through an opening in the cavern ceiling.");

            Item shrine = new Item("Riverside Shrine", "Beside the river",
                "The hooded man covers his eyes with one hand. Between two fingers, a single eye peeks out. " +
                "A shallow hollow has been worn into the palm of his outstretched hand. " +
                "Someone has scratched a prayer into the rock at his knees. 'Nim, god of thieves, look the other way.'",
                "undergroundRiver.shrine")
            { HoldsDescription = "resting in the palm of the" };
            if (initProps)
                AddOffering(shrine, 2);

            shrine.AddMove(new Move(MoveKey.offer.ToString(), "Place one gold coin in Nim's palm. (Religion)",
                soul => soul.Character.GetCoins()?.Gold >= OfferingCost && !HasNimEffect(soul.Character),
                soul => MakeOffering(soul, shrine)));
            river.AddItem(shrine);

            return river;
        }

        private static void AddOffering(Item shrine, int gold)
        {
            Coins? pile = shrine.Items.OfType<Coins>().FirstOrDefault();
            if (pile == null)
            {
                pile = new Coins(gold, 0);
                pile.AddOnAfterPickUpEvent(EventKey.TakeNimsOffering, true);
                shrine.AddItem(pile);
            }
            else
                pile.SetValues(pile.Gold + gold, pile.Silver);
        }

        private static Task MakeOffering(Soul soul, Item shrine)
        {
            Character player = soul.Character;
            lock (Character.TradeLock)
            {
                if (HasNimEffect(player))
                    return soul.SendAsync("Nim has already answered your offering.");

                Coins? purse = player.GetCoins();
                if (purse == null || purse.Gold < OfferingCost)
                    return soul.SendAsync("You need one gold coin to make an offering.");

                if (purse.Gold == OfferingCost && purse.Silver == 0)
                    purse.ClearHeldBy();
                else
                    purse.SetValues(purse.Gold - OfferingCost, purse.Silver);

                AddOffering(shrine, OfferingCost);

                player.BroadcastToSoulsInRoom($"{player.Name} places one gold coin in Nim's palm.");
                ResolveNimCheck(player, offering: true);
            }
            return Task.CompletedTask;
        }

        internal static void ResolveNimCheck(Character player, bool offering)
        {
            const int dc = 10;
            Roll roll = offering
                ? new Roll(player.GetModifer(Skill.Religion), RollType.SkillCheck, player)
                : new Roll(player.GetModifer(Ability.Wisdom), RollType.SavingThrow, player);
            bool success = offering ? roll.GetSum() >= dc : roll.BeatsDC(dc);
            string check = offering ? "Religion" : "Wisdom saving throw";
            player.BroadcastToSoulsInRoom(
                $"{player.Name} rolls {roll} ({check} vs DC {dc}) and {(success ? "succeeds" : "fails")}.");

            if (!offering && success)
            {
                player.BroadcastToSoulsInRoom($"As {player.Name} pockets the gold, Nim's stone eye looks the other way.");
                return;
            }

            var (status, dexterity, message) = (offering, success) switch
            {
                (true, true) => (Blessing, 2, $"The stone eye winks. {player.Name} is blessed by Nim for one hour (+2 Dexterity)."),
                (true, false) => (Rejection, 0, $"The gold settles in Nim's palm. Slowly, the stone fingers close over his remaining eye. {player.Name} has been rejected by Nim."),
                _ => (Curse, -2, $"The stone eye opens wide. {player.Name} is cursed by Nim for one hour (-2 Dexterity).")
            };
            if (!offering)
                player.BuffDebuffs.RemoveAll(b => b.Name is Blessing or Rejection);

            Effect effect = new Effect(status) { DexterityBonus = dexterity };
            player.AddBuffDebuff(new BuffDebuff(status, 3600 / Program.SecondsPerTurn, effect));
            player.BroadcastToSoulsInRoom(message);
        }

        public static void AddExits(Room river, Room toll, Room sluice)
        {
            river.AddExit(new Exit(
                "At one end of the bank",
                "Stone steps wind up the cavern wall to the tollbooth beside the bridge.",
                toll, $"{river.RoomKey}To{toll.RoomKey}"));

            river.AddExit(new Exit(
                "Beside the channel",
                "Stone steps lead up to an open doorway in the building's front wall.",
                sluice, $"{river.RoomKey}To{sluice.RoomKey}"));
        }
    }
}
