using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Metadata.Ecma335;
using System.Text;
using System.Threading.Tasks;
using fire_ash_server.Abstract_Entities;
using fire_ash_server.Enums;
using fire_ash_server.Moves;
using fire_ash_server.Moves.Attacks;
using fire_ash_server.Props;
using fire_ash_server.Props.Items;
using fire_ash_server.World;
using fire_ash_server.World.BioMechWorld.Temple;
using fire_ash_server.World.Goldfield;
using fire_ash_server.World.Goldfield.Cave;
using static fire_ash_server.Helpers;

namespace fire_ash_server
{
    internal static class Events
    {

        public static Dictionary<string, Func<Soul, Prop, Task<bool>>> events = new Dictionary<string, Func<Soul, Prop, Task<bool>>>();

        public static readonly Dictionary<EventKey, Func<Character, Character, Character, bool>> afterAttackEvents = new();

        public static void InitEvents()
        {
            events.Add(Description(EventKey.TriggerBearTrap), TriggerBearTrap());
            events.Add(Description(EventKey.PickUpBookOfLorath), TriggerPickedUpFromAlterOfLorath());
            events.Add(Description(EventKey.TriggerStealFlag), TriggerStealFlag());
            events.Add(Description(EventKey.GuardEntrance), GuardEntrance);
            events.Add(Description(EventKey.WickGuardsCourt), WickGuardsCourt);
            events.Add(Description(EventKey.ReturnFloodLedger), async (soul, prop) =>
            {
                if (prop is not Item ledger || !ThievesDen.KnowsFate(soul.Character))
                    return false;
                ThievesDen.ReturnLedger(soul.Character, ledger);
                await soul.SendAsync("Your fingers close on wet paper. When you open your hand, the ledger is back in the overseer's desk.");
                return true;
            });
            events.Add(Description(EventKey.TriggerIntroduction), TriggerIntroduction);
            events.Add(Description(EventKey.FelendrikAfterCombat), FelendrikAfterCombat);
            afterAttackEvents.Add(EventKey.FelendrikAfterAttack, FelendrikAfterAttack);
            events.Add(Description(EventKey.SellGoldberryToMira), SellGoldberryToMira);
            events.Add(Description(EventKey.GraveRatDeath), GraveRatDeath);
            events.Add(Description(EventKey.TakeNimsOffering), (soul, _) =>
            {
                UndergroundRiver.ResolveNimCheck(soul.Character, offering: false);
                return Task.FromResult(true);
            });
            events.Add(Description(EventKey.SealedSteelDoor), async (soul, _) =>
            {
                await soul.SendAsync("The steel door is sealed shut.");
                return true;
            });
            events.Add(Description(EventKey.VexisBlocksPassage), BlockPassage("Vexis"));
            events.Add(Description(EventKey.LilyBlocksPassage), BlockPassage("Lily"));
            events.Add(Description(EventKey.PuristGate), ZigzaggingStairway.PuristGate);
        }

        public static async Task<bool> RunEvents(Soul soul, Prop prop, ThreadSafeList<EventKey> events,
            ThreadSafeList<EventKey> eventsToBeRemoved, bool stopOnSuccess = false)
        {
            
            List<EventKey> successfulEvents = new();

            foreach (EventKey eventKey in events)
            {
                string key = Description(eventKey);

                if (!Events.events.TryGetValue(key, out var evt) || evt == null)
                    continue;

                if (!await evt(soul, prop))
                    continue;

                successfulEvents.Add(eventKey);
                if (stopOnSuccess)
                    break;
            }

            foreach (EventKey evnt in successfulEvents)
            {
                if (eventsToBeRemoved.Contains(evnt))
                {
                    events.Remove(evnt);
                    eventsToBeRemoved.Remove(evnt);
                }
            }
            return successfulEvents.Count > 0;
        }


        private static Task<bool> GraveRatDeath(Soul soul, Prop prop)
        {
            Character rat = (Character)prop;
            rat.BroadcastToSoulsInRoom($"As {rat.Name} dies, a chorus of voices screams in the minds of those closest to it.");
            GraveRatScream(rat);
            return Task.FromResult(true);
        }

        public static void GraveRatScream(Character center)
        {
            const int dc = 12;
            var victims = center.LivingGroupMembers();
            if (victims.Count == 0)
                return;

            int damage = new Roll(new Die(1, 8), 0, RollType.Damage, null).GetSum();
            center.CurrentRoom.BroadcastToSoulsInRoom($"The grave rat's scream rolls {damage} psychic damage (1d8).");
            foreach (Character victim in victims)
            {
                Roll save = new Roll(victim.GetModifer(Ability.Wisdom), RollType.SavingThrow, victim);
                bool saved = save.BeatsDC(dc);
                victim.BroadcastToSoulsInRoom(
                    $"{victim.Name} rolls {save} (Wisdom vs DC {dc}) and {(saved ? "succeeds" : "fails")}.");
                Damage scream = new Damage(damage, DamageType.Psychic, saved ? 0.5 : 1);
                victim.TakeDamage(scream, "the grave rat's dying scream");
            }
        }

        private static Task<bool> SellGoldberryToMira(Soul soul, Prop item)
        {
            Character player = soul.Character;
            if (item.Name != Names.Goldberry || player.TradingWith is not Character mira)
                return Task.FromResult(false);

            DateTime soon = DateTime.UtcNow.AddSeconds(10);
            if (mira.NextAmbientAction > soon && Behavior.CanBakePie(mira))
                mira.NextAmbientAction = soon;

            if (item.HasFlag(FlagKey.CountedForSale, mira.Id))
                return Task.FromResult(false);

            item.AddFlag(new Flag(FlagKey.CountedForSale, mira.Id));
            int sold = player.IncrementFlagCount(FlagKey.GoldberriesSold, mira.Id);
            if (sold == 3)
            {
                mira.Speak("Three! That's a pie. I'd save you a slice, but I know what I'm like.");
                mira.ModifyPersonalRelationshipAndBroadcast(player, 1);
            }
            else if (sold == 6)
            {
                mira.Speak($"Two pies' worth now. When folk ask how I got the berries, I'll tell them it was you, {player.Name}.");
                mira.ModifyRelationshipTo(player, 1);
            }
            return Task.FromResult(true);
        }

        private static bool FelendrikAfterAttack(Character bard, Character aggressor, Character victim)
        {
            if (bard.LeaderId != aggressor.Id || aggressor.Soul.IsDaemon || aggressor.InCombat)
                return false;

            int aggression = aggressor.GetRelationshipStatus(victim) switch
            {
                RelationshipStatus.good => 2,
                RelationshipStatus.bad => 0,
                _ => 1
            };
            Faction home = bard.HomeFaction;
            int loyalty = home == victim.Faction ? 2 : Relationship.Get(home, victim.Faction)?.GetStatus() switch
            {
                RelationshipStatus.good => 1,
                RelationshipStatus.bad => -1,
                _ => 0
            };
            int personal = bard.GetPersonalRelationship(victim) switch
            {
                >= 5 => 2,
                >= 1 => 1,
                < 0 => -1,
                _ => 0
            };
            int penalty = Math.Max(0, aggression + loyalty + personal);
            bard.ModifyPersonalRelationshipAndBroadcast(aggressor, -penalty);
            return true;
        }

        private static Task<bool> FelendrikAfterCombat(Soul soul, Prop prop)
        {
            Character player = soul.Character;
            if (prop is not Character bard || bard.LeaderId != player.Id || bard.DialogueManager == null ||
                bard.SpeakingTo != null || player.SpeakingTo != null || player.TradingWith != null ||
                bard.TradingWith != null || bard.CurrentRoom.Characters.Any(c => c.TradingWith == bard) ||
                bard.IsInHostileCombatWith(player))
                return Task.FromResult(false);

            // Select a single scene. Only consume the flag for the scene that actually plays.
            var scene = FelendrikDialogue.AfterCombat(bard, player);
            if (scene == null)
                return Task.FromResult(false);
            bard.DialogueManager.InitSpeakWith(player, scene);
            return Task.FromResult(true);
        }

        private static async Task<bool> TriggerIntroduction(Soul soul, Prop prop)
        {
            Character player = soul.Character;
            if (soul.IsDaemon || player.Dead || player.IsHidden() || player.InCombat ||
                player.EnableCombatWith != null || player.SpeakingTo != null || player.TradingWith != null)
                return false;

            if (prop is not Character npc || !npc.NPC || !npc.Soul.IsDaemon || npc.Dead ||
                npc.IsHidden() || npc.InCombat || npc.SpeakingTo != null || npc.LeaderId != null ||
                npc.DialogueManager == null || player.HasFlag(FlagKey.CompletedIntroduction, npc.Id))
                return false;

            if (npc.TradingWith != null || player.CurrentRoom.Characters.Any(c => c.TradingWith == npc))
                return false;

            await new SpeakTo(soul, npc).Execute(soul);
            return player.HasFlag(FlagKey.CompletedIntroduction, npc.Id);
        }

        private static async Task<bool> WickGuardsCourt(Soul soul, Prop entrance)
        {
            Character visitor = soul.Character;
            Character? wick = visitor.CurrentRoom.Characters.FirstOrDefault(c =>
                c.GetDialogueKey() == DialogueKey.Wick && c.Soul.IsDaemon && !c.Dead && c.IsInGroupWith(entrance) == true);
            if (wick == null || wick.Faction == visitor.Faction)
                return false;

            Character traveller = visitor.FindLeader() ?? visitor;
            string? refusal = WickDialogue.Refusal(wick, traveller);
            if (refusal == null && traveller.HasFlag(FlagKey.GrantedPassage, wick.Id))
                return false;

            if (!soul.IsDaemon)
            {
                await soul.SendAsync("Wick puts an arm across the passage.");
                wick.Speak(refusal ?? "One moment. A word at the counter first, if you please.");
            }
            return true;
        }

        private static async Task<bool> GuardEntrance(Soul soul, Prop entrance)
        {
            Character visitor = soul.Character;
            Character? guard = visitor.CurrentRoom.Characters.FirstOrDefault(c =>
                c.NPC && c.BehaviorKey == BehaviorKey.KettleGuard && c.Faction.KeyIs(FactionKey.KettleKeepers) && !c.Dead &&
                c.Soul.IsDaemon && c.IsInGroupWith(entrance) == true);

            if (guard == null || guard.Faction == visitor.Faction ||
                guard.GetRelationshipStatus(visitor) == RelationshipStatus.good)
                return false;

            await soul.SendAsync($"{guard.Name} steps into your path, blocking the entrance.");
            guard.Speak("Keepers only. If you have to ask, you aren't one.");
            return true;
        }

        private static Func<Soul, Prop, Task<bool>> BlockPassage(string name)
        {
            return async (soul, entrance) =>
            {
                if (!soul.Character.CurrentRoom.Characters.Any(c =>
                    c.NPC && c.Name == name && c.IsInGroupWith(entrance) == true))
                    return false;

                await soul.SendAsync($"{name} is blocking the way...");
                return true;
            };
        }

        public static Func<Soul, Prop, Task<bool>> TriggerStealFlag()
        {
            return (soul, prop) =>
            {
                if (prop.BelongsToFaction == null)
                    return Task.FromResult(true);

                FactionKey propFactionKey = (FactionKey)prop.BelongsToFaction;

                if (!prop.Flags.Any(f => f.Type == FlagKey.Stolen))
                {
                    prop.AddFlag(new Flag(FlagKey.Stolen, propFactionKey, soul.Character.CurrentRoom.RoomKey));

                    bool wasSeenByFaction = !soul.Character.IsHidden() && soul.Character.CurrentRoom.Characters.Any(c => !c.Dead && c.Faction == Faction.Get(propFactionKey));
                    if (wasSeenByFaction)
                        soul.Character.AddFlag(new Flag(FlagKey.Stole, propFactionKey, soul.Character.CurrentRoom.RoomKey));
                }

                return Task.FromResult(true);
            };
        }

        public static Func<Soul, Prop, Task<bool>> TriggerNegativeRep()
        {
            return (soul, prop) =>
            {
                foreach (Character character in soul.Character.CurrentRoom.Characters)
                {

                    if (prop.BelongsToFaction != null)
                    {
                        FactionKey factionKey = (FactionKey)prop.BelongsToFaction;
                        if (character.Faction == Faction.Get(factionKey))
                        {
                            Relationship.Set(FactionKey.Players, factionKey, -1);
                        }
                    }
                }

                return Task.FromResult(true);
            };
        }

        public static Func<Soul, Prop, Task<bool>> TriggerPickedUpFromAlterOfLorath()
        {
            return (soul, prop) =>
            {
                if (soul.Character.IsHidden())
                    return Task.FromResult(true);

                Item item = (Item)prop;
                if (item.LastHeldBy == null || item.LastHeldBy.Id != "templeOfLorath.altar")
                    return Task.FromResult(true);

                Character? servantOfLorath = soul.Character.CurrentRoom.Characters.FirstOrDefault(c => c.Title == "Servant of Lorath");
                if (servantOfLorath != null)
                {
                    servantOfLorath.Yell("Thief! Thief! You will be punished in Lorath's name!");
                }

                return Task.FromResult(true);
            };
        }

        public static Func<Soul, Prop, Task<bool>> TriggerBearTrap ()
        {
            return (soul, prop) =>
            {
                Item item = (Item)prop;
                if (item.HeldBy == null)
                    return Task.FromResult(false);
                if (soul.Character.IsHidden())
                    return Task.FromResult(false);
                if (item.SetByCharacterId == soul.Character.Id)
                    return Task.FromResult(false);

                Roll savingThrow = new Roll(soul.Character.GetModifer(Ability.Dexterity), RollType.SavingThrow, soul.Character);
                if (savingThrow.BeatsDC(14))
                {
                    soul.Character.BroadcastToSoulsInRoom($"{soul.Character.Name} steps into {item.Name}, succeeds on their Dexterity saving throw by rolling {savingThrow}, and quickly sidesteps out of its way before it snaps shut.");
                }
                else
                {
                    soul.Character.BroadcastToSoulsInRoom($"{soul.Character.Name} steps into {item.Name} fails on their Dexterity saving throw by rolling {savingThrow}.");
                    soul.Character.TakeDamage(new Damage(
                    new Roll(
                        new Die(1, 4),
                        0,
                        RollType.Damage,
                        null),
                    DamageType.Piercing), item.Name);
                    soul.Character.BroadcastToSoulsInRoom($"{soul.Character.Name} is stunned for 1 turn and rooted for {World.ConsumableList.BearTrapRootTurns} turns.");
                    soul.Character.AddBuffDebuff(new BuffDebuff(Description(Condition.Stunned), Condition.Stunned, 1));
                    soul.Character.AddBuffDebuff(new BuffDebuff(Description(Condition.Rooted), Condition.Rooted, World.ConsumableList.BearTrapRootTurns));

                    if (item.SetByCharacterId != null)
                    {
                        Room? currentRoom = prop.GetRoomLocation();
                        if (currentRoom != null)
                        {
                            Character? characterThatSetTrap = currentRoom.Characters.Where(c => c.Id == item.SetByCharacterId).FirstOrDefault();
                            if (characterThatSetTrap != null)
                                soul.Character.SetEnableCombatWith(characterThatSetTrap);
                        }
                        
                    }
                }

                item.HeldBy.Items.Remove(item);

                return Task.FromResult(true);
            };
        }

        /*
        public static void AddCharacterMoveFromCharacterAndIsAttacked(Character attackingCharacter)
        {
            attackingCharacter.AddOnBeforeMoveFromEvent(async (soul) => {
                if (attackingCharacter.InCombat)
                    return false;
                if (attackingCharacter.Dead)
                    return false;
                if (soul.Character.IsHidden())
                    return false; //idealy this would would not trigger the event so it could be re-run..


                Move move = new MeleeAttack(attackingCharacter.Soul, soul.Character);
                await move.Execute(attackingCharacter.Soul, soul.Character);

                return true; 
            }, 
            true);
        }

        public static void AddCharacterMoveToAndIsrangedAttacked(Character attackingCharacter, Prop moveTo)
        {
            moveTo.AddOnAfterMoveToEvent(async (soul) =>
            {
                if (attackingCharacter.InCombat)
                    return false;
                if (attackingCharacter.Dead)
                    return false;
                if (soul.Character.IsHidden())
                    return false;
                if (!attackingCharacter.EquippedItems.TryGetValue(Enums.InventorySlot.Ranged, out Item? rangedWeaoon))
                    return false;

                Move move = new RangedAttack(attackingCharacter.Soul, soul.Character);
                await move.Execute(attackingCharacter.Soul, soul.Character);

                return true;
            },
            true);
        }
        */
    }
}
