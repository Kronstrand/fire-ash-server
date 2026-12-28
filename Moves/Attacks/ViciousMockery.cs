using fire_ash_server.Abstract_Entities;
using fire_ash_server.Enums;
using fire_ash_server.Props;
using static fire_ash_server.Helpers;

namespace fire_ash_server.Moves.Attacks
{
    internal class ViciousMockery : Attack
    {
        private const string Spell = "Vicious Mockery";
        private const int AttackPenalty = -4;
        private static readonly string[] Insults =
        {
            "I've heard more threatening noises from a kettle.",
            "Hold still. I'm trying to find something to exaggerate.",
            "I'd write a verse about you, but the rhyme would have to do all the work.",
            "Was that the attack, or are we still rehearsing?",
            "Even your echo sounds embarrassed.",
            "I flinched out of courtesy.",
            "Once more, with menace.",
            "You'd struggle to frighten a pigeon.",
            "I've had worse from a last verse.",
            "Oh, good. A comic interlude.",
            "I'll tell them you were bigger.",
            "Somewhere, a scarecrow envies your work.",
            "Try it in a different key.",
            "You're the bit I leave out.",
            "Should I stand somewhere easier?",
            "The suspense was better.",
            "I've been heckled harder.",
            "Careful. You nearly had me interested.",
            "Even the rats are asking for a refund.",
            "You came in three beats late.",
            "I'll need a second verse for the excuses.",
            "Do you frighten yourself in puddles?",
            "I see why they sent you first.",
            "That sounded expensive. Mine was free.",
            "I'd clap, but you might do it again."
        };

        public ViciousMockery(Soul soul, Character target)
            : base(MoveKey.vm.ToString(), $"Cast {Spell} on {target.Name}.", target, RangeType.RangeSingleTarget)
        {
            Action = () =>
            {
                if (!IsValid(soul))
                {
                    EnablesCombat = false;
                    return Task.CompletedTask;
                }

                Character caster = soul.Character;
                int dc = caster.GetPassiveDC(Skill.Performance);
                Roll save = new Roll(target.GetModifer(Ability.Wisdom), RollType.SavingThrow, target);
                string cast = $"{caster.Name} casts {Spell} on {target.Name}. \"{Insults[GetRandomInt(Insults.Length)]}\"";
                if (save.BeatsDC(dc))
                {
                    caster.BroadcastToSoulsInRoom($"{cast}\n{target.Name} resists (Wisdom save: {save} vs DC {dc}).");
                    return Task.CompletedTask;
                }

                Damage damage = new Damage(new Roll(new Die(1, 6), 0, RollType.Damage, caster), DamageType.Psychic);
                target.TakeDamage(damage, caster, Spell,
                    $"{cast}\n{target.Name} fails the Wisdom save ({save} vs DC {dc}).", false);
                if (!target.Dead)
                {
                    Effect effect = new Effect(Spell);
                    effect.rollModifiers.Add(new RollModifier(RollType.Attack, AttackPenalty));
                    target.AddBuffDebuff(new BuffDebuff("mocked", 1, effect));
                    caster.BroadcastToSoulsInRoom($"{target.Name} is mocked ({AttackPenalty} to attack rolls for 1 turn).");
                }
                return Task.CompletedTask;
            };
        }

        // A ranged spell needs a visible target but no ranged weapon.
        public override bool IsValid(Soul soul)
        {
            Character caster = soul.Character;
            return caster.HasFeat(FeatKey.ViciousMockery) && Prop is Character target &&
                caster.LookAt == target && target != caster && target.CurrentRoom == caster.CurrentRoom &&
                !target.Dead && !target.IsHidden() && target.GetLightState(caster) != Light.Darkness;
        }
    }
}
