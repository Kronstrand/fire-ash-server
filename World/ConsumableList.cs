using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.NetworkInformation;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;
using fire_ash_server.Abstract_Entities;
using fire_ash_server.Enums;
using fire_ash_server.Moves;
using fire_ash_server.Moves.Attacks;
using fire_ash_server.Props;
using fire_ash_server.Props.Items;
using fire_ash_server.Props.Items.Weapons;
using static fire_ash_server.Helpers;

namespace fire_ash_server.World
{
    internal static class ConsumableList
    {
        public static Dictionary<ConsumableKey, Func<Soul, Item, Task>> ConsumableEffects = new Dictionary<ConsumableKey, Func<Soul, Item, Task>>();

        public static string BearTrapName = "Bear Trap";
        public const int BearTrapRootTurns = 3;
        public static string ScrollofEntanglementName = "Scroll of Entanglement";
        public static string HealingPotionName = "Healing Potion";

        public static void InitConsumableDicts()
        {
            ConsumableEffects.TryAdd(ConsumableKey.HealthPotion, UseHealthPotion());
            ConsumableEffects.TryAdd(ConsumableKey.SetBearTrap, SetBearTrap());
            ConsumableEffects.TryAdd(ConsumableKey.EatFood, EatFood());
            ConsumableEffects.TryAdd(ConsumableKey.ResurrectSoul, ResurrectSoul());
            ConsumableEffects.TryAdd(ConsumableKey.RechargeResurrectionStone, RechargeResurrectionStone());
            ConsumableEffects.TryAdd(ConsumableKey.BookOfTwoWeapons, ReadFeatBook(FeatKey.DualWield, "dual-wielding"));
            ConsumableEffects.TryAdd(ConsumableKey.BookOfStealth, ReadFeatBook(FeatKey.Stealth, "stealth"));
            ConsumableEffects.TryAdd(ConsumableKey.BookOfPickpocketing,
                ReadFeatBook(FeatKey.PickPocket, "pickpocketing", FeatKey.Stealth));
            ConsumableEffects.TryAdd(ConsumableKey.ThrowBoneDust, ThrowAtGroup);
            ConsumableEffects.TryAdd(ConsumableKey.ThrowStiffGraveRat, ThrowAtGroup);
            ConsumableEffects.TryAdd(ConsumableKey.EatRatPie, (soul, item) =>
            {
                Character eater = soul.Character;
                Effect ward = new Effect(item.Name) { DamageImmunity = DamageType.Psychic };
                int turns = 3600 / Program.SecondsPerTurn;
                eater.AddBuffDebuff(new BuffDebuff("immune to psychic damage", turns, ward));
                eater.BroadcastToSoulsInRoom($"{eater.Name} eats a small pie with a knotted crust.");
                return soul.SendAsync("Your thoughts fall quiet. You are immune to psychic damage for one hour.");
            });
        }

        public static Consumable GraveRatPie() => new Consumable(
            "Grave Rat Pie",
            "A small pie sealed with a knot of pastry. The scent of rosemary barely conceals something earthy beneath the crust. " +
            "Eating it grants immunity to psychic damage for one hour.",
            ConsumableKey.EatRatPie, 1)
        {
            UsableInCombat = false,
            Sellable = false
        };

        public static Consumable BoneDust() => new Consumable(
            Names.BoneDust,
            "Fine ivory powder clings to the seams of a linen pouch. It smells faintly of marrow. " +
            "Throw it at a character to expose everyone nearby, including allies. On a failed DC 12 Constitution save, " +
            "breathing creatures take 1 damage per turn and suffer a -3 penalty to attack rolls for 3 turns.",
            ConsumableKey.ThrowBoneDust, 1)
        {
            HasTarget = true,
            Range = RangeType.RangeSingleTarget
        };

        public static Consumable StiffGraveRat() => new Consumable(
            "Stiff Grave Rat",
            "The rat is rigid, its mouth frozen open. A faint whisper prickles at the back of your mind. " +
            "Throw it at a character. Everyone in their group, including allies, takes 1d8 psychic damage " +
            "or half on a successful DC 12 Wisdom save.",
            ConsumableKey.ThrowStiffGraveRat, 1)
        {
            HasTarget = true,
            Range = RangeType.RangeSingleTarget
        };

        private static Task ThrowAtGroup(Soul soul, Item item)
        {
            Character user = soul.Character;
            Character? target = Consume.CharacterTarget(user, item);
            if (target == null || !user.Inventory.Items.Contains(item))
            {
                ((Consumable)item).WasNotConsumed = true;
                return soul.SendAsync($"Look at a living character in this room before throwing {item.Name}.");
            }

            if (user.IsHidden())
                user.Unhide();
            if (target != user)
                user.EnableCombatWith = new ToxicRelationship(target, false, isAttack: true);

            Room room = user.CurrentRoom;
            if (((Consumable)item).ConsumeKey == ConsumableKey.ThrowStiffGraveRat)
            {
                room.BroadcastToSoulsInRoom($"{user.Name} throws a stiff grave rat at {target.Name}. " +
                    "On impact, a chorus of voices screams in the minds of those closest to it.");
                Events.GraveRatScream(target);
                return Task.CompletedTask;
            }

            room.BroadcastToSoulsInRoom(
                $"{user.Name} throws a pouch of bone dust at {target.Name}. It bursts on impact, scattering fine white powder over everyone nearby.");
            foreach (Character victim in target.LivingGroupMembers())
            {
                if (!victim.NeedsToBreathe)
                {
                    room.BroadcastToSoulsInRoom($"{victim.Name} is unaffected by the bone dust.");
                    continue;
                }

                Roll save = new Roll(victim.GetModifer(Ability.Constitution), RollType.SavingThrow, victim);
                if (save.BeatsDC(12))
                {
                    room.BroadcastToSoulsInRoom($"{victim.Name} resists the bone dust (Constitution save: {save}).");
                    continue;
                }

                Effect dust = new Effect(Names.BoneDust);
                dust.rollModifiers.Add(new RollModifier(RollType.Attack, -3));
                victim.AddBuffDebuff(new BuffDebuff(Names.BoneDust, 3, dust));
                room.BroadcastToSoulsInRoom(
                    $"{victim.Name} fails the Constitution save ({save}) and is affected by Bone Dust for 3 turns.");
            }
            return Task.CompletedTask;
        }

        public static string SetResurrectionMark(Character character)
        {
            while (true)
            {
                int rndInt = GetRandomInt(100);

                if (rndInt < 55)
                {
                    return $"{character.Name} draws breath once more.";
                }

                BuffDebuff buffDebuff = new BuffDebuff();
                buffDebuff.UnlimitedTurn = true;

                if (rndInt < 75)
                {
                    if (character.Constition < 5)
                        continue;

                    buffDebuff.Name = Names.MarkOfDeath;
                    character.Wisdom += 2;
                    character.ChangeConstitutionAndUpdateHp(-2);

                    character.AddBuffDebuff(buffDebuff);
                    return $"{character.Name} draws breath once more, clearly marked by death.";
                }
                else if (rndInt < 95)
                {
                    if (character.Wisdom < 5)
                        continue;

                    buffDebuff.Name = Names.CameBackWrong;
                    character.Strength += 2;
                    character.Wisdom -= 2;

                    character.AddBuffDebuff(buffDebuff);
                    return $"{character.Name} is alive once more, but the person who returned is not quite the same.";
                }
                else
                {
                    if (character.Intelligence < 5 || character.Constition < 4)
                        continue;

                    buffDebuff.Name = Names.HollowedOut;
                    character.Intelligence += 2;
                    character.ChangeConstitutionAndUpdateHp(+1);
                    character.Wisdom -= 1;
                    character.Charisma -= 2;

                    character.AddBuffDebuff(buffDebuff);
                    return $"{character.Name} returns to life, but their eyes seem distant, as if a part of them was left behind.";
                }
            }
        }

        public static Func<Soul, Item, Task> ResurrectSoul()
        {
            return async (soul, consumedItem) =>
            {
                if (consumedItem is not Consumable)
                    return;
                Consumable consumable = (Consumable)consumedItem;
                if (consumable.CharacterId == "")
                    return;

                Character? resurrectCharacter;
                Program.WorldSoul.SoulstonedCharacters.TryGetValue(consumable.CharacterId, out resurrectCharacter);

                if (resurrectCharacter == null)
                    return;
                Item? ressurectionStone = soul.Character.GetItem(Names.ResurrectionStone);
                Item? wolfSkull = soul.Character.GetItem(Names.WolfSkull);

                if (ressurectionStone != null && wolfSkull != null)
                {
                    if (ressurectionStone.State != PropState.Depleted)
                    {
                        string txt = $"{soul.Character.Name} sinks into the energy of {FormatPossessive(resurrectCharacter.Name)} soulstone, " +
                            $"the ambient air turns heavy, summoning the faint, unseen presence of Azel. Guided by the stone's pull, " +
                            $"{soul.Character.Name} uses their resurrection stone to release {resurrectCharacter.Name} from the stone's silent prison.";

                        await resurrectCharacter.Soul.SendAsync(txt);
                        soul.Character.BroadcastToSoulsInRoom(txt);

                        resurrectCharacter.CurrentHP = resurrectCharacter.HP;
                        string returnedTxt = SetResurrectionMark(resurrectCharacter);

                        resurrectCharacter.LivesAgain();
                        resurrectCharacter.GoToRoom(soul.Character.CurrentRoom, false);
                        resurrectCharacter.MoveToGroup(soul.Character);
                        soul.Character.BroadcastToSoulsInRoom(returnedTxt);

                        if (GetRandomInt(4) == 0)
                        {
                            _ = soul.SendAsync($"{wolfSkull.Name} cracks from the immense energy and disintegrates.");
                            soul.Character.DestroyHeldItem(wolfSkull);
                        }

                        ressurectionStone.State = PropState.Depleted;
                        _ = soul.SendAsync($"{ressurectionStone.Name} has been depleted.");
                    }
                    else
                    {
                        _ = soul.SendAsync($"{ressurectionStone.Name} is depleted. Azel whispers in your mind: \"The stone is empty. Pay with your own blood, and it shall awaken again.\"");
                        consumable.WasNotConsumed = true;
                    }

                }
                else
                {
                    soul.Character.BroadcastToSoulsInRoom($"{soul.Character.Name} sinks into the energy of {FormatPossessive(resurrectCharacter.Name)} soulstone, but nothing happens...");
                    consumable.WasNotConsumed = true;
                }

                return;
            };
        }

        public static Func<Soul, Item, Task> RechargeResurrectionStone()
        {
            return (soul, consumedItem) =>
            {
                if (consumedItem is not Consumable)
                    return Task.CompletedTask;
                Consumable consumable = (Consumable)consumedItem;
                
                consumable.WasNotConsumed = true;

                if (consumable.State == PropState.Depleted)
                {
                    string txt = $"{soul.Character.Name} sacrifices a part of their vitality, and {consumable.Name} begins to glow with renewed power.";
                    soul.Character.BroadcastToSoulsInRoom(txt);
                    soul.Character.SetHealth(soul.Character.CurrentHP /= 2);
                    consumable.State = PropState.Default;
                }
                else
                {
                    _ = soul.SendAsync($"{consumable.Name} vibrates softly, a faint warmth flowing through it. Azel's power already fills the stone.");
                }
                return Task.CompletedTask;
            };
        }

        public static Func<Soul, Item, Task> EatFood()
        {
            return (soul, consumedItem) =>
            {
                Roll hpRoll = new Roll(
                    new Die(1, 12),
                    2,
                    RollType.None,
                    soul.Character);

                soul.Character.BroadcastToSoulsInRoom($"{soul.Character.Name} eats {consumedItem.Name}, rolls {hpRoll} and gains {hpRoll.GetSum()} health points.");
                soul.Character.GainLife(hpRoll.GetSum());

                return Task.CompletedTask;
            };
        }

        public static Func<Soul, Item, Task> UseHealthPotion()
        {
            return (soul, consumedItem) =>
            {
                Roll hpRoll = new Roll(
                    new Die(1, 6),
                    2,
                    RollType.None,
                    soul.Character);

                soul.Character.BroadcastToSoulsInRoom($"{soul.Character.Name} drinks a healing potion, rolls {hpRoll} and gains {hpRoll.GetSum()} health points.");
                soul.Character.GainLife(hpRoll.GetSum());

                return Task.CompletedTask;
            };
        }

        public static Func<Soul, Item, Task> SetBearTrap()
        {
            Item trap = new Item("Loaded Beartrap", $"This bear trap deals 1d4 piercing damage, stuns its target for 1 turn, and roots them for {BearTrapRootTurns} turns.", 25);
            trap.AddOnAfterMoveToEvent(
                EventKey.TriggerBearTrap,
                true);
            trap.MakeUnpickupable();

            return (soul, consumedItem) =>
            {
                soul.Character.CurrentRoom.AddItem(trap);
                trap.MoveToGroup(soul.Character);
                //trap.Hide(10 + soul.Character.GetModifer(Skill.Stealth));
                soul.Character.CurrentRoom.BroadcastToSoulsInRoom($"{soul.Character.Name} sets {trap.Name}.");
                trap.SetByCharacterId = soul.Character.Id;

                return Task.CompletedTask;
            };
        }

        public static Item BearTrap()
        {
            //should be hidden

            Item trap = new Item("Loaded Beartrap", $"This bear trap deals 1d4 piercing damage, stuns its target for 1 turn, and roots them for {BearTrapRootTurns} turns.", 6);
            trap.AddOnAfterMoveToEvent(
                EventKey.TriggerBearTrap, 
                true);

            Consumable unloadedTrap = new Consumable(
                BearTrapName,
                $"When set, this bear trap deals 1d4 piercing damage, stuns its target for 1 turn, and roots them for {BearTrapRootTurns} turns.",
                ConsumableKey.SetBearTrap,
                trap.VendorValue);

            return unloadedTrap;
        }

        private static Func<Soul, Item, Task> ReadFeatBook(FeatKey feat, string skill, FeatKey? prerequisite = null)
        {
            return (soul, consumedItem) =>
            {
                ((Consumable)consumedItem).WasNotConsumed = true;

                if (soul.Character.HasFeat(feat))
                {
                    _ = soul.SendAsync("This book has nothing to teach you.");
                }
                else if (prerequisite is FeatKey required && !soul.Character.HasFeat(required))
                {
                    _ = soul.SendAsync($"You need to learn {Description(required)} before you can follow the lessons in this book.");
                }
                else
                {
                    soul.Character.AddFeat(feat);
                    _ = soul.SendAsync($"* As you read through the book, you acquire the feat of {skill}. *");
                }

                return Task.CompletedTask;
            };
        }


        /*
        public static Consumable ScrollOfEntanglement()
        {
            int turns = 4;
            Consumable scrollOfEntanglement = new Consumable(
                ScrollofEntanglementName,
                $"Casting Entanglement successfully will root the target for {turns} turns. A rooted target can't move.",
                (soul) =>
                {
                    if (!(soul.Character.lookAtBeforeInventory is Character))
                        return Task.CompletedTask;

                    Character characterToAttack = (Character)soul.Character.lookAtBeforeInventory;
                    Roll savingThrow = new Roll(characterToAttack.GetModifer(Ability.Dexterity), RollType.SavingThrow, characterToAttack);
                    if (!savingThrow.BeatsDC(15 + soul.Character.GetModifer(Skill.Arcana)))
                    {
                        characterToAttack.Conditions.Add(new ActiveCondition(Condition.Rooted, turns));
                        soul.Character.BroadcastToSoulsInRoom($"{soul.Character.Name} begins to read from a scroll to cast Entanglement. {characterToAttack.Name} fails their Dexterity saving throw, rolling {savingThrow}. They become entangled for {turns} turns.");
                    }
                    else
                    {
                        soul.Character.BroadcastToSoulsInRoom($"{soul.Character.Name} begins to read from a scroll to cast Entanglement. {characterToAttack.Name} succeeds their Dexterity saving throw, rolling {savingThrow}.");
                    }

                    soul.Character.SetEnableCombatWith(characterToAttack);

                    return Task.CompletedTask;
                },
                39);

            scrollOfEntanglement.HasTarget = true;

            return scrollOfEntanglement;
        }

        public static Consumable ARC2000()
        {
            Weapon weapon = new AetherRotCannon2000();
            //make sure to enable combat
            Consumable cannon = new Consumable(
                weapon.Name,
                weapon.Description + $" For a single use, {weapon.Name} deals {weapon.DamageDie}+{weapon.Modifier} {weapon.DamageType} damage with a high probability of hitting its target.",
                async (soul) =>
                {
                    Character lookAtCharacter;
                    if (soul.Character.lookAtBeforeInventory is Character)
                    {
                        lookAtCharacter = (Character)soul.Character.lookAtBeforeInventory;
                        RangedAttack rangedAttack = new RangedAttack(soul, lookAtCharacter);
                        rangedAttack.weapon = weapon;
                        await rangedAttack.Execute(soul);
                    }
                },
                70);
            cannon.Weapon = weapon;
            cannon.Range = RangeType.RangeSingleTarget;
            cannon.Requirement = Attack.AttackIsValid;
            cannon.NotAvailable = Attack.InvalidAttack;
            cannon.HasTarget = true;

            return cannon;
        }

        public static Consumable BookOfHealth()
        {
            return new Consumable(
                "Book of Health",
                "Grants the gift of increased health points.",
                (soul) =>
                {
                    _ = soul.SendAsync("* As you read through the book, you gain 6 additional health points. *");
                    soul.Character.HP += 6;
                    soul.Character.GainLife(6);

                    return Task.CompletedTask;
                },
                45);
        }

        public static Consumable BookOfDualWield()
        {
            return new Consumable(
                "Book of Two Weapons",
                "Teaches the art of dual-wielding",
                async (soul) =>
                {
                    await soul.SendAsync("* As you read through the book, you acquire the feat of dual-wielding. *");
                    soul.Character.AddFeat(FeatKey.DualWield);
                },
                130);
        }
        */

        public static Item HealthPotion()
        {
            return new Consumable(
                HealingPotionName,
                "A potion that restores health, healing for 1d6+2 health points when consumed.",
                ConsumableKey.HealthPotion,
                30);
        }

        public static Item GoldBerryPie()
        {
            return Food("Gold Berry Pie");
        }

        public static Item Food(string name)
        {
            Item food = new Consumable(
                name,
                "A simple portion of food, suitable for eating.",
                ConsumableKey.EatFood,
                0.8);
            food.UsableInCombat = false;
            
            return food;
        }

        public static Item Soulstone(Character character)
        {
            Consumable soulstone = new Consumable(
                $"Soulstone of {character.NameWithTitle()}",
                $"A flickering soul is trapped within the stone, bearing the likeness of {character.NameWithTitle()}. {character.Description}", 
                ConsumableKey.ResurrectSoul, 
                10000);
            soulstone.Subtype = PropSubtype.Soulstone;
            soulstone.CharacterId = character.Id;
            Program.WorldSoul.SoulstonedCharacters.TryAdd(character.Id, character);
            character.Soul.PlacedInSoulstone = soulstone;

            return soulstone;
        }

        public static Item SoulstoneDust()
        {
            return new Item(
                "Soulstone Ashes",
                "The pale remnants of a shattered soulstone, carrying the last traces of a forgotten soul's essence.",
                0.2
);
        }

        public static Item ResurrectionStone()
        {
            Consumable resurrectionStone = new Consumable(
                Names.ResurrectionStone,
                "A stone orb carrying the faint presence of Azel. " +
                "The sigil of Lorath has been etched into its surface, " +
                "marking it as a vessel entrusted to their care.",
                ConsumableKey.RechargeResurrectionStone,
                500);
            resurrectionStone.State = PropState.Default;

            return resurrectionStone;
        }

        public static Consumable BookOfStealth() => new Consumable(
            "Book of Stealth",
            "A slim manual on the art of moving unseen. The inside cover is stamped 'PROPERTY OF THE PENNY COURT'. " +
            "Someone has written beneath it, 'If you got this far without waking the librarian, skip the first chapter.'",
            ConsumableKey.BookOfStealth, 130)
        { UsableInCombat = false };

        public static Consumable BookOfPickpocketing() => new Consumable(
            "Book of Pickpocketing",
            "A Penny Court training manual with a little leather purse sewn into the back cover. " +
            "The first exercise is to slip a coin into the purse without ringing the tiny brass bell inside. " +
            "Someone has stolen the bell.\nRequires Stealth.",
            ConsumableKey.BookOfPickpocketing, 130)
        { UsableInCombat = false };

        public static Item BookOfTwoWeapons()
        {
            Consumable bookofTwoWeapons =  new Consumable(
                "Book of Two Weapons",
                "A book that teaches the art of wielding two weapons at once.",
                ConsumableKey.BookOfTwoWeapons,
                130);
            bookofTwoWeapons.UsableInCombat = false;
            
            return bookofTwoWeapons;
        }

    }
}
