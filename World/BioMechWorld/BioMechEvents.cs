using fire_ash_server.Enums;
using fire_ash_server.Props;
using fire_ash_server.Moves.Attacks;
using static fire_ash_server.Helpers;

namespace fire_ash_server.World.BioMechWorld
{
    internal static class BioMechEvents
    {
        public static async Task<bool> ShadecreeperAmbush(Soul soul, Prop exit)
        {
            Character player = soul.Character;
            Character? archer = player.CurrentRoom.Characters.FirstOrDefault(c =>
                c.NPC && c.Name == "Shadecreeper" && !c.Dead && !c.InCombat);
            if (archer?.GetRangedWeapon() == null || player.IsHidden())
                return false;

            var attack = new RangedAttack(archer.Soul, player);
            await attack.Execute(archer.Soul, player);
            return attack.EnablesCombat;
        }

        public static Func<Soul, Task<bool>> RustBeetleAmbush(Character beetle)
        {
            // The before-move hook removes runOnce delegates even when they return false.
            bool attacked = false;
            return async soul =>
            {
                if (attacked || beetle.Dead || beetle.InCombat || soul.Character.IsHidden())
                    return false;

                var attack = new MeleeAttack(beetle.Soul, soul.Character);
                await attack.Execute(beetle.Soul, soul.Character);
                attacked = attack.EnablesCombat;
                return attacked;
            };
        }

        public static async Task<bool> NexusBridgeBreeze(Soul soul, Prop prop)
        {
            await soul.SendAsync("A cold breeze wafts in from beyond the door, carrying a hint of metallic chill.");
            return true;
        }

        public static async Task<bool> SqueeEscapes(Soul soul, Prop prop)
        {
            await soul.SendAsync("A biomechanical rat scurries out from the enclosed room, " +
                "its metallic spine glinting as it vanishes into the shadows.");
            soul.Character.CurrentRoom.BroadcastToSoulsInRoom("\"Aah Squee?! Where did you go now?\" " +
                "a muffled, robotic-sounding voice emanates from the enclosed room.");
            return true;
        }

        public static async Task<bool> WeaponsTraderNod(Soul soul, Prop prop)
        {
            if (prop is not Character trader || soul.Character.IsHidden())
                return false;

            trader.SetLookAt(soul.Character);
            await soul.SendAsync($"{trader.Name} gives you a measured look, a subtle nod suggesting you make a purchase or continue on your journey.");
            return true;
        }

        private static readonly string[] ArmorGreetings =
        {
            "Armor isn't just metal and plates; it's an art of the old world, refined with a touch of the future. What's your preference, antiquity or innovation?",
            "In this stall, each piece of armor carries a legacy. My eye discerns the worth in every alloy. What do you seek, a shield for the soul or a mask for the mind?",
            "Under this helmet, vision is clarity. Every curve, every seam, serves a purpose. Tell me, what do you need protection from, the world outside or the one within?"
        };

        public static Task<bool> ArmorTraderGreeting(Soul soul, Prop prop)
        {
            if (prop is not Character trader || soul.Character.IsHidden())
                return Task.FromResult(false);

            trader.Speak(ArmorGreetings[Random.Shared.Next(ArmorGreetings.Length)]);
            return Task.FromResult(true);
        }

        public static Task<bool> AuroraHealing(Soul soul, Prop prop) => Heal(soul, prop, true);
        public static Task<bool> EriskaHealing(Soul soul, Prop prop) => Heal(soul, prop, false);

        private static Task<bool> Heal(Soul soul, Prop prop, bool aurora)
        {
            Character player = soul.Character;
            if (prop is not Character { Dead: false } || player.IsHidden() || player.CurrentHP >= player.HP)
                return Task.FromResult(false);

            if (aurora)
                player.CurrentRoom.BroadcastToSoulsInRoom(
                    $"Aurora turns to greet {player.Name} with a serene smile. " +
                    $"She extends her hand, resting it lightly on {FormatPossessive(player.Name)} shoulder, " +
                    $"and a soothing warmth flows through them as she heals their wounds.");
            else
                player.CurrentRoom.BroadcastToSoulsInRoom(
                    $"With a slow gesture, Eriska traces a pattern in the air, and faint ribbons of light drift toward {player.Name}. " +
                    $"The energy settles over {FormatPossessive(player.Name)} wounds, " +
                    $"stitching them closed with a soft, fleeting warmth before fading into nothing.");

            player.GainLife(player.HP - player.CurrentHP);
            return Task.FromResult(true);
        }

        public static async Task<bool> ReleaseFromIncubator(Soul soul, Prop prop)
        {
            Character player = soul.Character;
            if (prop != player || player.Dead)
                return false;

            // A second skill check can free the player before combat. Retire the
            // pending one-shot event without moving them after a later fight.
            if (!player.CurrentRoom.RoomKey.StartsWith("Incubator", StringComparison.Ordinal))
                return true;

            Room chamber = Program.WorldSoul.GetRoom(RoomKey.CreationChamber);
            await soul.SendAsync($"Suddenly, the floor beneath you begins to shift and open. " +
                $"The membrane tears away, and you are flushed out of the enclosed space in a rush of fluids, " +
                $"tumbling into the larger chamber beyond. The fluid is warm and viscous, carrying you with surprising force. " +
                $"As you emerge, you find yourself lying on a slick, metallic surface, " +
                $"surrounded by the eerie, mechanical environment of the larger chamber.");
            await soul.MoveCharToRoomAndSendDescriptionAsync(chamber);
            player.MoveToGroup(chamber.Items.First(item => item.Name == "Incubator Pod"));
            return true;
        }
    }
}
