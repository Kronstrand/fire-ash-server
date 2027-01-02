using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Net.Sockets;
using System.Text.Json.Serialization;
using fire_ash_server.Abstract_Entities;
using fire_ash_server.Dialogue;
using fire_ash_server.Enums;
using fire_ash_server.Moves;
using fire_ash_server.Moves.Attacks;
using fire_ash_server.Props.Items;
using fire_ash_server.Props.Items.Armoring;
using fire_ash_server.Props.Items.Weapons;
using fire_ash_server.World;
using fire_ash_server.World.AI;
using Newtonsoft.Json.Linq;
using static fire_ash_server.Helpers;

namespace fire_ash_server.Props
{
    internal class Character : Prop, IJsonOnDeserialized
    {       
        [JsonInclude]   public string Title = "";
        [JsonInclude]   public bool NPC = true;
        [JsonInclude]   public bool NeedsToBreathe = true;
        [JsonIgnore]    public Room CurrentRoom;
        [JsonPropertyName("CurrentRoom")]
        [JsonInclude]   public string CurrentRoomSerialization
                        { 
                            get => Program.WorldSoul.GetRoomKey(CurrentRoom);
                            set => CurrentRoom = Program.WorldSoul.GetRoom(value);     
                        }      

        [JsonIgnore]    public Room? LastRoom;
        [JsonIgnore]    private Prop? lookAt;
        [JsonIgnore]    public Prop? lookAtBeforeInventory;
        [JsonIgnore]    public ThreadSafeList<Prop> LookedAt = new ThreadSafeList<Prop>();
        [JsonInclude]   private List<CreatureType> Types;
        [JsonInclude]   public Kindred Kindred { get; set; }
        [JsonInclude]   public Gender Gender { get; set; }
        [JsonInclude]   public int Strength { get; set; }
        [JsonInclude]   public int Dexterity { get; set; }
        [JsonInclude]   public int Constition { get; set; }
        [JsonInclude]   public int Wisdom { get; set; }
        [JsonInclude]   public int Intelligence { get; set; }
        [JsonInclude]   public int Charisma { get; set; }
        [JsonInclude]   private int hp { get; set; }
        private int currentHP;
        [JsonInclude]   public int CurrentHP
        {
            get => currentHP;
            set
            {
                if (currentHP == value)
                    return;
                currentHP = value;
                UpdateTargetHp();
            }
        }
        [JsonInclude]   public Weapon DefaultHand = new Fist();

        [JsonInclude]   public bool UniqueName;

        [JsonInclude]   public List<string> Feats = new List<string>();

        [JsonIgnore]    public ThreadSafeList<BuffDebuff> BuffDebuffs = new ThreadSafeList<BuffDebuff>();
        [JsonPropertyName("BuffDebuffs")]
        [JsonInclude]   public List<BuffDebuff> ConditionsSerializable
                        {
                            get => BuffDebuffs.ToList();
                            set => BuffDebuffs = new ThreadSafeList<BuffDebuff>(value);
                        }
        [JsonInclude]   public Faction Faction;
        [JsonInclude]   public bool IsInfluencer = true; //consider change to enum: 1) None (can't infuence), 2) Normal, 3) High (2x)
        [JsonInclude]   public Dictionary<Skill, int> Skills = new Dictionary<Skill, int>();
        [JsonInclude]   public ConcurrentDictionary<InventorySlot, Item> EquippedItems = new ConcurrentDictionary<InventorySlot, Item>();
        // This character's opinion of each other character, keyed by their ID.
        [JsonInclude]   public ConcurrentDictionary<string, int> PersonalRelationships = new();
        [JsonInclude]   public Inventory Inventory = new Inventory();
        [JsonInclude]   public Journal Journal;
        [JsonIgnore]    public DialogueManager? DialogueManager;
        [JsonInclude]   private DialogueKey? dialogueKey;
        [JsonIgnore]    public Character? TradingWith;
        [JsonInclude]   public bool IsTrader = false;
        [JsonInclude]   public int? MinimumTradeReputation;

        public bool CanTradeWith(Character customer) =>
            IsTrader && (MinimumTradeReputation == null || GetRelationShipTo(customer).Value >= MinimumTradeReputation);
        [JsonInclude]   public double TradeModifier = 0.0;
        [JsonIgnore]    public Character? SpeakingTo;
        [JsonIgnore]    private Dictionary<Prop, ThreadSafeList<string>> UsedMovesOnProp = new Dictionary<Prop, ThreadSafeList<string>>();
        [JsonIgnore]    public bool InitAttack = true;
        [JsonIgnore]    public ToxicRelationship? EnableCombatWith = null;
        [JsonInclude]   public bool InCombat;
        [JsonInclude]   public EventKey? OnDeathEvent;
        private ThreadSafeList<EventKey> onAfterSellEvents = new();
        private ThreadSafeList<EventKey> onAfterSellEventsToBeRemoved = new();

        [JsonInclude, JsonPropertyName("OnAfterSellEvents")]
        public List<EventKey> OnAfterSellEventsSerializable
        {
            get => onAfterSellEvents.ToList();
            set => onAfterSellEvents = new(value);
        }

        [JsonInclude, JsonPropertyName("OnAfterSellEventsToBeRemoved")]
        public List<EventKey> OnAfterSellEventsToBeRemovedSerializable
        {
            get => onAfterSellEventsToBeRemoved.ToList();
            set => onAfterSellEventsToBeRemoved = new(value);
        }

        private ThreadSafeList<EventKey> onAfterAttackEvents = new();
        private ThreadSafeList<EventKey> onAfterAttackEventsToBeRemoved = new();

        [JsonInclude, JsonPropertyName("OnAfterAttackEvents")]
        public List<EventKey> OnAfterAttackEventsSerializable
        {
            get => onAfterAttackEvents.ToList();
            set => onAfterAttackEvents = new(value);
        }

        [JsonInclude, JsonPropertyName("OnAfterAttackEventsToBeRemoved")]
        public List<EventKey> OnAfterAttackEventsToBeRemovedSerializable
        {
            get => onAfterAttackEventsToBeRemoved.ToList();
            set => onAfterAttackEventsToBeRemoved = new(value);
        }

        private ThreadSafeList<EventKey> onAfterCombatEvents = new();
        private ThreadSafeList<EventKey> onAfterCombatEventsToBeRemoved = new();

        [JsonInclude, JsonPropertyName("OnAfterCombatEvents")]
        public List<EventKey> OnAfterCombatEventsSerializable
        {
            get => onAfterCombatEvents.ToList();
            set => onAfterCombatEvents = new(value);
        }

        [JsonInclude, JsonPropertyName("OnAfterCombatEventsToBeRemoved")]
        public List<EventKey> OnAfterCombatEventsToBeRemovedSerializable
        {
            get => onAfterCombatEventsToBeRemoved.ToList();
            set => onAfterCombatEventsToBeRemoved = new(value);
        }
        [JsonInclude]   public bool Dead;
        [JsonInclude]   private string deathDescription;
        [JsonInclude]   public DateTime TimeOfDeath;
        [JsonIgnore]    public Soul Soul;
        [JsonInclude]   public static Dictionary<string, List<Func<string, string, string>>> hitReactions = new Dictionary<string, List<Func<string, string, string>>>();
        [JsonIgnore]    public Action<Soul, Character>? OnBeforeSpeakTo;
        [JsonIgnore]    public Action<Soul, Character>? OnAfterSpeakTo;

        [JsonInclude]   public BehaviorKey BehaviorKey = BehaviorKey.None;
        [JsonInclude]   public string? PostRoomKey;
        [JsonInclude]   public string? PostPropId;
        [JsonInclude]   public string? LeaderId;
        [JsonInclude]   private Faction? OriginalFaction;
        [JsonIgnore]    public Faction HomeFaction => OriginalFaction ?? Faction;
        [JsonInclude]   public Stack<Goal> Goals = new Stack<Goal>();
        [JsonInclude]   public DateTime LastAte { get; set; } = DateTime.UtcNow;
        [JsonInclude]   public DateTime LastAmbientAction { get; set; } = DateTime.UtcNow;
        [JsonInclude]   public DateTime NextAmbientAction { get; set; } = DateTime.UtcNow.AddMinutes(Random.Shared.Next(3, 9));

        public Character() { }

        void IJsonOnDeserialized.OnDeserialized()
        {
            // NPCs saved in different room files still belong to the same world faction.
            if (NPC && Faction?.Name != null)
                Faction = Program.WorldSoul.GetFaction(Faction.Name) ?? Faction;
            if (OriginalFaction != null)
                OriginalFaction = Program.WorldSoul.GetFaction(OriginalFaction.Name) ?? OriginalFaction;
        }

        public Character(Soul soul, string name) : base(name, "", name + "-" + Guid.NewGuid().ToString())
        {
            CurrentRoom = Program.WorldSoul.GetRoom(RoomKey.Void);
            Soul = soul;
            NPC = false;

            init();
            Journal = new Journal(this);

            Types = new List<CreatureType> { CreatureType.Humanoid };
            Kindred = Kindred.Human;
            Gender = RollGender();
            Strength = Roll(3, 6).Sum();
            Dexterity = Roll(3, 6).Sum();
            Constition = Roll(3, 6).Sum();
            Wisdom = Roll(3, 6).Sum();
            Intelligence = Roll(3, 6).Sum();
            Charisma = Roll(3, 6).Sum();

            HP = 8 + GetModifer(Ability.Constitution);
            UniqueName = true;

            DeathDescription = "";

        }
        public Character(string name, string description, Kindred kindred, CreatureType creatureType, int strength, int dexterity, int constition, int intelligence, int wisdom, int charisma, string deathDescription) : base(name, description, Guid.NewGuid().ToString())
        {

            CurrentRoom = Program.WorldSoul.Rooms[Description(RoomKey.Void)];
            init();
            Journal = new Journal(this);

            Types = new List<CreatureType> {creatureType};
            Kindred = kindred;
            Gender = RollGender();
            Strength = strength;
            Dexterity = dexterity;
            Constition = constition;
            Intelligence = intelligence;
            Wisdom = wisdom;
            Charisma = charisma;

            Faction = Program.WorldSoul.GetFaction(FactionKey.Wilders);

            DeathDescription = deathDescription;

            Soul = new Soul(this);
        }

        public void init()
        {
            Inventory.HeldBy = this;
        }

        public static Character? GetCharacterFromId(string id)
        {
            //not including solestoned characters
            foreach(Room room in Program.WorldSoul.Rooms.Values)
            {
                Character? character = room.Characters.Where(c => c.Id == id).FirstOrDefault();
                if (character != null) 
                    return character;
            }
            
            return null;
        }

        [JsonInclude]
        public string DeathDescription
        {
            get 
            {
                if (deathDescription == "")
                    return $"{Name} lies motionless, their frame slumped as if the weight of existence itself had finally become too much. No grand farewell, no final words, just the quiet departure of something that was here, and now is not..";
                return deathDescription; 
            } 
            set { deathDescription = value; }
        }

        public string NameWithTitle()
        {
            if (Title == "")
                return Name;

            return $"{Name} the {Title}";
        }

        public static Faction NewPersonalFaction(string name)
        {
            Faction personal = new Faction(name);
            Faction playerFactionTemplate = Program.WorldSoul.GetFaction(FactionKey.Players);

            var relationships1 = Program.WorldSoul.Relationships.Where(r => r.Faction1 == playerFactionTemplate).ToList();
            foreach (Relationship rel in relationships1)
            {
                Relationship.CreateNew(personal, rel.Faction2, rel.Value);
            }

            var relationships2 = Program.WorldSoul.Relationships.Where(r => r.Faction2 == playerFactionTemplate).ToList();
            foreach (Relationship rel in relationships2)
            {
                Relationship.CreateNew(rel.Faction1, personal, rel.Value);
            }

            return personal;
        }

        public void ChangeConstitutionAndUpdateHp(int addCon)
        {
            int oldModifier = GetModifer(Ability.Constitution);

            Constition += addCon;

            int newModifier = GetModifer(Ability.Constitution);

            int modifierDifference = newModifier - oldModifier;

            SetMaxHpOnly(hp + modifierDifference);
        }

        public void SetMaxHpOnly(int newMaxHp)
        {
            if (hp == newMaxHp)
                return;
            hp = newMaxHp;
            currentHP = Math.Min(currentHP, hp);
            UpdateTargetHp();
        }

        [JsonIgnore]
        public int HP
        {
            get => hp;
            set
            {
                if (value < 0)
                    throw new ArgumentException("HP cannot be negative.");

                int diff = value - hp;
                if (diff == 0)
                    return;
                currentHP = diff > 0 ? Math.Min(currentHP + diff, value) : Math.Max(0, currentHP + diff);
                hp = value;
                UpdateTargetHp();
            }
        }

        public bool HasItem(string itemName)
        {
            return GetItem(itemName) != null;
        }

        public Item? GetItem(string itemName)
        {
            //should this exlude bodyparts?
            Item? item = Inventory.Items.FirstOrDefault(i => i.Name == itemName);
            if (item != null)
                return item;

            return EquippedItems.Values.FirstOrDefault(i => i.Name == itemName);
        }

        public void AddOnAfterSellEvent(EventKey key, bool runOnce)
        {
            onAfterSellEvents.Add(key);
            if (runOnce)
                onAfterSellEventsToBeRemoved.Add(key);
        }

        public Task RunOnAfterSellEvents(Soul seller, Item item)
        {
            return Events.RunEvents(seller, item, onAfterSellEvents, onAfterSellEventsToBeRemoved);
        }

        public void AddOnAfterAttackEvent(EventKey key, bool runOnce)
        {
            onAfterAttackEvents.Add(key);
            if (runOnce)
                onAfterAttackEventsToBeRemoved.Add(key);
        }

        public void RunOnAfterAttackEvents(Character aggressor, Character victim)
        {
            if (onAfterAttackEvents.Count == 0)
                return;

            foreach (EventKey key in onAfterAttackEvents)
            {
                if (Events.afterAttackEvents.TryGetValue(key, out var react) && react(this, aggressor, victim)
                    && onAfterAttackEventsToBeRemoved.Contains(key))
                {
                    onAfterAttackEvents.Remove(key);
                    onAfterAttackEventsToBeRemoved.Remove(key);
                }
            }
        }

        public void AddOnAfterCombatEvent(EventKey key, bool runOnce)
        {
            onAfterCombatEvents.Add(key);
            if (runOnce)
                onAfterCombatEventsToBeRemoved.Add(key);
        }

        public async Task RunOnAfterCombatEvents(List<Character> survivors)
        {
            if (onAfterCombatEvents.Count == 0)
                return;

            foreach (Character player in survivors)
                if (!player.Soul.IsDaemon && player.CurrentRoom == CurrentRoom)
                    await Events.RunEvents(player.Soul, this, onAfterCombatEvents, onAfterCombatEventsToBeRemoved);
        }

        public void SetPost(Prop post)
        {
            if (!MoveToGroup(post))
                throw new InvalidOperationException("The post must be in the character's room.");

            PostRoomKey = CurrentRoom.RoomKey;
            PostPropId = post.Id;
            BehaviorKey = BehaviorKey.ReturnToPost;
            NextAmbientAction = DateTime.UtcNow;
        }

        public bool CanSpeakHere() =>
            PostRoomKey == null || (CurrentRoom.RoomKey == PostRoomKey &&
                GetGrouping()?.Props.Any(p => p.Id == PostPropId) == true);

        public void SetDialogue(DialogueKey dialogueKey)
        {
            this.dialogueKey = dialogueKey;
            SetDialogueManager();
        }
        public DialogueKey? GetDialogueKey()
        {
            return dialogueKey;
        }

        public void SetDialogueManager()
        {
            if (dialogueKey == null)
                return;
            
            Dialogues.Registry.TryGetValue((DialogueKey)dialogueKey, out Func<DialogueNode>? getDialogeuNode);
            if (getDialogeuNode != null)
                CreateDialogueManager(getDialogeuNode());      
        }

        public Item? GetLookingAtUnpickupable()
        {
            return LookedAt.LastOrDefault(p => p.GetType() == typeof(Item) && !p.IsPickupable()) as Item;
        }

        public void AddBuffDebuff(BuffDebuff buffDebuff)
        {
            if (buffDebuff.Unique)
                BuffDebuffs.RemoveAll(b => b.Name == buffDebuff.Name);

            BuffDebuffs.Add(buffDebuff);
        }

        public bool HasCondition(Condition condition)
        {
            foreach(BuffDebuff activeCondition in BuffDebuffs)
            {
                if (activeCondition.Condition == condition)
                    return true;
            }
            return false;
        }

        public void TickConditionsDown(IReadOnlySet<BuffDebuff>? conditionsAtTurnStart = null)
        {
            // Only combat turns supply a snapshot. World turns advance noncombatants only.
            bool combatTurn = conditionsAtTurnStart != null;
            if (Dead || InCombat != combatTurn)
                return;
            
            List<string> removedConditionsAndBuffs = new List<string>();
            ThreadSafeList<BuffDebuff> buffsDebuffsToBeRemoved = new ThreadSafeList<BuffDebuff>();
            foreach (BuffDebuff buffDebuff in BuffDebuffs)
            {

                // Refreshing a condition replaces the instance, so it keeps its full duration.
                if (buffDebuff.UnlimitedTurn || (conditionsAtTurnStart != null && !conditionsAtTurnStart.Contains(buffDebuff)))
                    continue;

                buffDebuff.Turns--;

                if (buffDebuff.Name == Names.BoneDust)
                {
                    TakeDamage(new Damage(new Roll(new Die(1, 1), 0, RollType.None, null), DamageType.None), Names.BoneDust);
                    if (Dead)
                        return;
                }

                if (buffDebuff.Turns == 0)
                {
                    string status = buffDebuff.Name == Names.BoneDust ? "affected by Bone Dust" : buffDebuff.Name;
                    if (!removedConditionsAndBuffs.Contains(status))
                        removedConditionsAndBuffs.Add(status);

                    buffsDebuffsToBeRemoved.Add(buffDebuff);
                }
            }
            BuffDebuffs.RemoveAll(buffsDebuffsToBeRemoved);

            string conditions = "";
            for (int i = 0; i < removedConditionsAndBuffs.Count; i++)
            {
                if (i == 0)
                {
                    if (combatTurn)
                    {
                        conditions = $"At the end of their turn, {Name} is no longer " + removedConditionsAndBuffs[i];
                    }
                    else
                    {
                        conditions = $"{Name} is no longer " + removedConditionsAndBuffs[i];
                    }
                }
                //not last item
                else if (i + 1 != removedConditionsAndBuffs.Count)
                {
                    conditions += $", {removedConditionsAndBuffs[i]}";
                }
                //last item and not first
                else
                {
                    conditions += $", and {removedConditionsAndBuffs[i]}";
                }

                if (i + 1 == removedConditionsAndBuffs.Count)
                    conditions += ".";
            }
            if (conditions != "")
            {
                BroadcastToSoulsInRoom(conditions);
            }
        }

        public void BroadcastActiveConditions()
        {
            string conditions = "";
            List<BuffDebuff> buffDebuffs = BuffDebuffs.Where(b => b.Condition != null).ToList();
            for (int i = 0; i < buffDebuffs.Count; i++)
            {
                if (i == 0)
                    conditions += $"{Name} is " + Description(buffDebuffs[i].Condition);
                //not last item
                else if (i + 1 != buffDebuffs.Count)
                {
                    conditions += $", {Description(buffDebuffs[i].Condition)}";
                }
                //last item and not first
                else
                {
                    conditions += $", and {Description(buffDebuffs[i].Condition)}";
                }

                if (i + 1 == buffDebuffs.Count)
                    conditions += ".";
            }
            if (conditions != "")
                BroadcastToSoulsInRoom(conditions);
        }

        public double GetTotalCoinValue()
        {
            Coins? coins = GetCoins();
            if (coins == null)
                return 0.0;
            return coins.Gold + (coins.Silver * 0.1);
        }
        public bool TransferCoinTo(Character toCharacter, int gp, int silver)
        {
            if (gp < 0 || silver < 0)
                return false;
            if (gp == 0 && silver == 0)
                return true;

            Coins? coins = GetCoins();
            if (coins == null)
                return false;

            // Make change in whole silver, even if the payer only carries gold.
            long remaining = (coins.Gold - gp) * 10L + coins.Silver - silver;
            if (remaining < 0)
                return false;

            if (remaining == 0)
                Inventory.Items.Remove(coins);
            else
                coins.SetValues((int)(remaining / 10), (int)(remaining % 10));

            toCharacter.AddCoins(new Coins(gp, silver));
            return true;
        }

        internal Coins? GetCoins()
        {
            foreach(Item item in Inventory.Items)
            {
                if (item is Coins)
                    return (Coins)item;
            }

            return null;
        }

        private void AddCoins(Coins coins)
        {
            Coins? charCoins = GetCoins();
            if (charCoins == null)
                AddToInventory(coins, true);
            else
            {
                charCoins.SetValues(
                    charCoins.Gold + coins.Gold,
                    charCoins.Silver + coins.Silver);
            }
        }

        internal static readonly object TradeLock = new();

        public bool TryBuyItem(Character seller, Item item, (int Gold, int Silver) price)
        {
            lock (TradeLock)
            {
                if (!item.Sellable || item.HeldByCharacter() != seller ||
                    (seller.IsTrader && item.HeldBy != seller.Inventory) ||
                    !TransferCoinTo(seller, price.Gold, price.Silver))
                    return false;

                AddToInventory(item);
                return true;
            }
        }

        public void SetEnableCombatWith(Character enemy)
        {
            EnableCombatWith = new ToxicRelationship(enemy, true);
        }

        public void SetFaction(FactionKey faction)
        {
            Faction next = Faction.Get(faction);
            if (!NPC && Faction != next)
                OriginalFaction ??= Faction;
            Faction = next;
        }

        public void AddCreatureType(CreatureType creatureType)
        {
            Types.Add(creatureType);
        }

        public bool IsOfCreatureType(CreatureType creatureType)
        {
            return Types.Contains(creatureType);
        }

        public int GetPersonalRelationship(Character other)
        {
            return PersonalRelationships.GetValueOrDefault(other.Id, 0);
        }

        public (string Description, decimal TradeAdjustment) GetPersonalOpinion(Character other)
        {
            return GetPersonalRelationship(other) switch
            {
                <= -5 => ("very unfavorable", 0.15m),
                <= -3 => ("unfavorable", 0.10m),
                < 0 => ("slightly unfavorable", 0.05m),
                0 => ("neutral", 0m),
                < 3 => ("slightly favorable", -0.05m),
                < 5 => ("favorable", -0.10m),
                _ => ("very favorable", -0.15m)
            };
        }

        public decimal GetTradeModifier(Character customer)
        {
            decimal factionAdjustment = GetRelationshipStatus(customer) switch
            {
                RelationshipStatus.bad => 0.10m,
                RelationshipStatus.good => -0.10m,
                _ => 0m
            };
            // Even the best price must stay on the vendor's side of the item's base value.
            return Math.Clamp((decimal)TradeModifier + factionAdjustment +
                GetPersonalOpinion(customer).TradeAdjustment, 0m, 1m);
        }

        public void ModifyPersonalRelationship(Character other, int modifier)
        {
            PersonalRelationships.AddOrUpdate(other.Id, modifier, (_, score) => score + modifier);
        }

        public void ModifyPersonalRelationshipAndBroadcast(Character other, int modifier)
        {
            if (modifier == 0)
                return;

            ModifyPersonalRelationship(other, modifier);
            string reaction = modifier > 0 ? "seems pleased with" : "disapproves of";
            CurrentRoom.BroadcastToSoulsInRoom($"{Name} {reaction} {other.Name}.");
        }

        public void ModifyRelationshipTo(Character? character, int modifier)
        {
            if (character == null || Faction == character.Faction || modifier == 0 || !IsInfluencer || !character.IsInfluencer)
                return;

            Relationship rel = GetRelationShipTo(character);
            rel.Value += modifier;

            string change = modifier > 0 ? "improves" : "worsens";
            if (modifier is > 5 or < -5)
                change += " greatly";
            else if (modifier is 1 or -1)
                change += " slightly";

            string message;
            if (NPC != character.NPC)
            {
                Character player = NPC ? character : this;
                Faction faction = NPC ? Faction : character.Faction;
                message = $"{FormatPossessive(player.Name)} reputation with {faction.Name} {change}.";
            }
            else
                message = $"The relationship between {Faction.Name} and {character.Faction.Name} {change}.";

            CurrentRoom.BroadcastToSoulsInRoom(message);
        }

        public void Speak(string message)
        {
            CurrentRoom.BroadcastToSoulsInRoom($"{Name} says: \"{message}\"");
        }

        public void Yell(string message)
        {
            var rooms = CurrentRoom.Exits.Select(e => e.GoToRoom).Distinct();

            foreach (Room room in rooms)
            {
                room.BroadcastToSoulsInRoom($"From {CurrentRoom.Name}, someone yells: \"{message}\"");
            }
            CurrentRoom.BroadcastToSoulsInRoom($"{Name} yells: \"{message}\"");
        }

        public void CreateDialogueManager(DialogueNode startingNode)
        {
            DialogueManager = new DialogueManager(this, startingNode);
        }

        public string? GetHitReaction(string attacker, string target)
        {
            if (!hitReactions.ContainsKey(Name))
            {
                return null;
            }

            Random rand = new Random();

            int rndIndex = rand.Next(hitReactions[Name].Count);
            return hitReactions[Name][rndIndex].Invoke(attacker, target);
        }

        public int RollInitiative()
        {
            return Roll(1, 20).Sum() + GetModifer(Ability.Dexterity);
        }

        public void SendCurrentHpSate()
        {
            if (Soul.Socket == null)
                return;

            _ = Soul.SendAsync($"$[hp]{CurrentHP}/{HP}$[hpend]");
        }

        private string TargetHpMessage => $"$[targethp]{Math.Max(0, CurrentHP)}/{HP}$[targethpend]";

        private void UpdateTargetHp()
        {
            if (Soul == null || CurrentRoom == null)
                return;

            foreach (Character viewer in GetCharactersLookingAt())
                if (viewer != this && viewer.Soul?.IsDaemon == false)
                    _ = viewer.Soul.SendAsync(TargetHpMessage);
        }

        private bool ApplyDamage(Damage damage, string? preDmgMessage = null)
        {
            if (GetAllEffectsIncludingFeatsAndBuffs().Any(e => e.DamageImmunity == damage.DamageType))
            {
                string intro = string.IsNullOrEmpty(preDmgMessage) ? "" : preDmgMessage + "\n";
                BroadcastToSoulsInRoom($"{intro}{Name} is immune to {Description(damage.DamageType).ToLower()} damage.");
                return false;
            }
            if (damage.Amount == 0)
            {
                BroadcastToSoulsInRoom($"{Name} takes {damage}.");
                return false;
            }
            CurrentHP -= damage.Amount;
            return true;
        }

        public void TakeDamage(Damage damage, Character sourceChar, string sourceName, string preDmgMessage, bool fromAttack)
        {
            if (!ApplyDamage(damage, preDmgMessage))
                return;

            if (preDmgMessage != null || preDmgMessage != "")
                preDmgMessage += "\n";

            string message = "";
            if (IsHidden())
            {             
                message = preDmgMessage + $"In the shadows {Name} takes {damage} from {sourceChar.Name}'s {sourceName} and is revealed.";
                Unhide();
            }
            else
            {
                message = preDmgMessage + $"{Name} takes {damage} from {sourceChar.Name}'s {sourceName}.";
            }

            if (fromAttack)
            {
                string? hitReaction = GetHitReaction(sourceChar.Name, this.Name);
                if (hitReaction != null)
                    message += $"\n{hitReaction}.";
            }

            BroadcastToSoulsInRoom(message);
            SendCurrentHpSate();
            TestDeath();
        }
        public void TakeDamage(Damage damage, string sourceName)
        {
            if (!ApplyDamage(damage))
                return;

            string message = "";
            if (IsHidden())
            {
                message = $"In the shadows {Name} takes {damage} from {sourceName} and is revealed.";
                Unhide();
            }
            else
            {
                message = $"{Name} takes {damage} from {sourceName}.";
            }

            BroadcastToSoulsInRoom(message);
            SendCurrentHpSate();
            TestDeath();           
        }

        public void GainLife(int addHp)
        {
            if (CurrentHP + addHp > HP)
                CurrentHP = HP;
            else
                CurrentHP += addHp;
            SendCurrentHpSate();
        }

        public void SetHealth(int hp)
        {
            if (hp > HP)
                CurrentHP = HP;
            else
                CurrentHP = hp;

            SendCurrentHpSate();
            TestDeath();
        }

        public void TestDeath()
        {
            if (CurrentHP > 0)
                return;

            Dies($"{Name} falls to the ground - dead.\n\n" + DeathDescription);
        }

        public void Dies(string deathMessage)
        {
            if (!Dead)
            {
                if (CurrentHP > 0)
                    CurrentHP = 0;

                Dead = true;
                Soul.UpdateCombatState();
                TimeOfDeath = DateTime.UtcNow;
                BuffDebuffs.Clear();
                if (deathMessage != "")
                    BroadcastToSoulsInRoom(deathMessage);

                if (OnDeathEvent is EventKey key && Events.events.TryGetValue(Description(key), out var onDeath))
                    _ = onDeath(Soul, this);
            }

            CurrentRoom.FlagCombatMightBeResolved();
        }

        public void LivesAgain()
        {
            Dead = false;
            int tenPercent = (int)Math.Ceiling(HP * 0.10);
            CurrentHP = Math.Max(tenPercent, CurrentHP);
        }

        public async Task Interrupt()
        {
            if (Soul.Socket == null)
                return;

            await Soul.SendAsync("$[cancel]");
            if (TradingWith != null)
            {
                SetLookAt(TradingWith);
                TradingWith = null;
            }

            //Soul.CancelAndResetTokenSource();
            Soul.StopReceiveFromLoop();
        }

        public int GetAC()
        {
            int ac = 10;
            EquippedItems.TryGetValue(InventorySlot.Body, out Item? armor);
            if (armor is Armor)
                ac = ((Armor)armor).AC;
            else  
                ac += GetModifer(Ability.Dexterity);

            EquippedItems.TryGetValue(InventorySlot.OffHand, out Item? shield);
            if (shield is Shield)
                ac += 2;

            return ac;
        }

        public string? GetRangedAttackDescription(Weapon weapon, Prop prop)
        {
            return weapon.GetAttackDescription(Name, prop);
        }

        public string? GetMainHandAttackDescription(Prop prop)
        {
            Weapon weapon = GetMainHand();
            string? s = weapon.GetType().FullName;
            return weapon.GetAttackDescription(Name, prop);
        }

        public string? GetOffHandAttackDescription(Prop prop)
        {
            return GetOffHand().GetOffHandAttackDescription(Name, prop.Name);
        }

        public string? GetTeethAttackDescription(Prop prop)
        {
            return GetTeethWeapon().GetAttackDescription(
                Name,
                prop);
        }

        public Roll GetMeleeAttackRoll(Weapon meleeWeapon, Character target)
        {
           return new Roll(GetModifer(Skill.CloseCombat) + meleeWeapon.GetModifierAgainst(target), RollType.Attack, this);
        }

        public Roll GetRangedAttackRoll(Weapon rangedWeapon, Character target)
        {
            int modifier = GetModifer(Skill.RangedCombat) + rangedWeapon.GetModifierAgainst(target);
            if (lookAt is Character && IsInGroupWith((Character)lookAt) == true)
                modifier -= 5;
            return new Roll(modifier, RollType.Attack, this);
        }

        public Damage GetRangedDamageRoll(Weapon rangedWeapon, Character target)
        {
            return new Damage(
                new Roll(rangedWeapon.DamageDie, GetModifer(Ability.Dexterity) + rangedWeapon.GetModifierAgainst(target), RollType.Damage, this),
                rangedWeapon.DamageType);
        }

        public Damage GetMainMeleeDamageRoll(Weapon mainHandWeapon, Character target)
        {
            return new Damage(
                new Roll(mainHandWeapon.DamageDie, GetModifer(Ability.Strength) + mainHandWeapon.GetModifierAgainst(target), RollType.Damage, this),
                mainHandWeapon.DamageType);
        }

        public Damage GetOffHandDamageRoll(Weapon offHandWeapon, Character target)
        {
            return new Damage(
                new Roll(offHandWeapon.DamageDie, offHandWeapon.GetModifierAgainst(target), RollType.Damage, this),
                offHandWeapon.DamageType);
        }

        public Weapon? GetRangedWeapon()
        {
            if (EquippedItems.TryGetValue(InventorySlot.Ranged, out Item? rangedWeapon))
                if (rangedWeapon is Weapon)
                    return (Weapon)rangedWeapon;

            return null;
        }

        public Weapon GetMainHand()
        {
            if (EquippedItems.TryGetValue(InventorySlot.MainHand, out Item? mainHand))
                if (mainHand is Weapon)
                    return (Weapon)mainHand;

            return DefaultHand;
        }

        public Weapon GetOffHand()
        {
            if (EquippedItems.TryGetValue(InventorySlot.OffHand, out Item? offHand))
                if (offHand is Weapon)
                    return (Weapon)offHand;

            return DefaultHand;
        }

        public Weapon GetTeethWeapon()
        {
            if (EquippedItems.TryGetValue(InventorySlot.Teeth, out Item? teeth))
                if (teeth is Weapon)
                    return (Weapon)teeth;

            return DefaultHand;
        }

        public bool TryUnequipFromSlot(InventorySlot inventorySlot)
        {
            Item? item = RemoveEquippedItem(inventorySlot);
            if (item == null)
                return false;

            Inventory.AddItem(item);
            return true;
        }

        public Item? RemoveEquippedItem(InventorySlot inventorySlot)
        {
            if (!EquippedItems.TryRemove(inventorySlot, out Item? item))
                return null;

            foreach (Effect effect in item.EquipEffects)
                Effects.Remove(effect);

            return item;
        }

        public void AttackWithRangedWeapon(Character characterToAttack, Weapon? weapon)
        {
            if (weapon == null)  
                weapon = GetRangedWeapon();
            if (weapon == null)
                return;

            string? attack = GetRangedAttackDescription(weapon, characterToAttack);
            Roll roll = GetRangedAttackRoll(weapon, characterToAttack);
            if (roll.GetSum() >= characterToAttack.GetAC())
            {
                Damage damage = GetRangedDamageRoll(weapon, characterToAttack);

                characterToAttack.TakeDamage(
                    damage,
                    this,
                    weapon.Name,
                    attack + SingleHitMessage(roll),
                    true);
            }
            else
            {
                BroadcastToSoulsInRoom(attack + SingleMissMessage(roll));
            }
        }

        public void AttackWithMainHand(Character characterToAttack, Weapon? weaponOverride)
        {
            //weapon override not implemented.
            string? attack = GetMainHandAttackDescription(characterToAttack);
            Weapon weapon = GetMainHand();
            Roll roll = GetMeleeAttackRoll(weapon, characterToAttack);
            if (roll.GetSum() >= characterToAttack.GetAC())
            {
                Damage damage = GetMainMeleeDamageRoll(weapon, characterToAttack);
                characterToAttack.TakeDamage(
                    damage,
                    this,
                    weapon.Name,
                    attack + SingleHitMessage(roll),
                    true);
            }
            else
            {
                BroadcastToSoulsInRoom(attack + SingleMissMessage(roll));
            }
        }

        public int GetPassiveDC(Skill skill)
        {
            return 10 + GetModifer(skill);
        }
        public int GetPassiveDC(Ability ability)
        {
            return 10 + GetModifer(ability);
        }

        public void AttackWithOffhand(Character characterToAttack, Weapon? weaponOverride)
        {
            //weapon override not implemented.
            string? attack = GetOffHandAttackDescription(characterToAttack);
            Weapon weapon = GetOffHand();
            Roll roll = GetMeleeAttackRoll(weapon, characterToAttack);
            if (roll.GetSum() >= characterToAttack.GetAC())
            {
                Damage damage = GetMainMeleeDamageRoll(weapon, characterToAttack);
                characterToAttack.TakeDamage(
                    damage,
                    this,
                    weapon.Name,
                    attack + SingleHitMessage(roll),
                    true);
            }
            else
            {
                BroadcastToSoulsInRoom(attack + SingleMissMessage(roll));
            }
        }

        public void AttackWithTeeth(Character characterToAttack, Weapon? weaponOverride)
        {
            //weapon override not implemented.
            string? attack = GetTeethAttackDescription(characterToAttack);
            Weapon weapon = GetTeethWeapon();
            Roll roll = GetMeleeAttackRoll(weapon, characterToAttack);
            if (roll.GetSum() >= characterToAttack.GetAC())
            {
                Damage damage = GetMainMeleeDamageRoll(weapon, characterToAttack);
                characterToAttack.TakeDamage(
                    damage,
                    this,
                    weapon.Name,
                    attack + SingleHitMessage(roll),
                    true);
                
                if (characterToAttack.Dead)
                    return;

                //poison damage    
                Roll savingThrow = new Roll(characterToAttack.GetModifer(Ability.Constitution), RollType.SavingThrow, characterToAttack);
                if (!savingThrow.BeatsDC(13))
                {
                    Roll dmgRoll = new Roll(new Die(1,4), 0, RollType.Damage, this);
                    Damage poisonDmg = new Damage(dmgRoll, DamageType.Poison);
                    string preDmgMessage = $"{characterToAttack.Name} fails constitution saving throw against {FormatPossessive(this.Name)} poisonous bite with a roll of {savingThrow}.";
                    characterToAttack.TakeDamage(poisonDmg, this, "venom", preDmgMessage, true);
                }
                else
                {
                    BroadcastToSoulsInRoom($"{characterToAttack.Name} succeeds constitution saving throw against {FormatPossessive(this.Name)} poisonous bite with a roll of {savingThrow}.");
                }   
            }
            else
            {
                BroadcastToSoulsInRoom(attack + SingleMissMessage(roll));
            }
        }

        public string AddToInventory(Item itemToAdd)
        {
            return AddToInventory(itemToAdd, false);
        }

        private string AddToInventory(Item itemToAdd, bool newCoins)
        {
            itemToAdd.RemoveFromCurrentGrouping();
            if (itemToAdd is Coins && !newCoins)
            {
                itemToAdd.ClearHeldBy();
                AddCoins((Coins)itemToAdd);              
            }
            else
                Inventory.AddItem(itemToAdd);
            LookBackFromItem(itemToAdd);
            string toolTip = "";
            if (!NPC && Soul.InventoryToolTip < 4)
            {
                toolTip = " (Type 'i' and press Enter to open inventory)";
                Soul.InventoryToolTip++;
            }
            return $"{Name} added {itemToAdd.Name} to their inventory.{toolTip}";
        }

        public void AddEquippedItem(InventorySlot inventorySlot, Item item)
        {
            item.LastHeldBy = item.HeldBy;
            item.ClearHeldBy();
            if (!EquippedItems.TryAdd(inventorySlot, item))
                throw new Exception($"{Description(inventorySlot)} has already an equipped item.");
            item.HeldBy = this;

            foreach(Effect effect in item.EquipEffects)
                Effects.Add(effect);

            LookBackFromItem(item);
        }
        public void AddCarriedItem(Item item, Item MoveTo)
        {
            MoveTo.AddItem(item);
            LookBackFromItem(item);
        }

        public void DestroyHeldItem(Item item)
        {
            if (item.HeldBy is Inventory)
                Inventory.Items.Remove(item);
            else
                foreach (KeyValuePair<InventorySlot, Item> kvp in EquippedItems)
                {
                    if (kvp.Value.Name == item.Name)
                        RemoveEquippedItem(kvp.Key);
                }
            ItemPopulation.Destroy(item);
        }

        public void GoToRoom(Room room, bool broadcast, Action? onArrival = null, Room? via = null)
        {
            Console.WriteLine($"{Name} changes room: {CurrentRoom.Name} -> {room.Name}");
            InCombat = room.InCombat;

            Room departure = CurrentRoom;
            LastRoom = via ?? departure;
            RemoveFromCurrentRoom();
            CurrentRoom = room;
            CurrentRoom.Characters.Add(this);
            Soul.UpdateCombatState();

            Exit? exitInNewRoom = CurrentRoom.Exits.Where(exit => exit.GoToRoom == LastRoom).FirstOrDefault();
            if (exitInNewRoom != null)
                MoveToGroup(exitInNewRoom);

            ResetLookAt();

            if (broadcast)
            {
                departure.BroadcastToSoulsInRoom($"{Name} left, heading in the direction of {room.Name}.", this);
                if (LastRoom.RoomKey == Description(RoomKey.Void))
                    room.BroadcastToSoulsInRoom($"{Name} enters The {room.Name}.", this);
                else
                    room.BroadcastToSoulsInRoom($"{Name} enters The {room.Name} from The {LastRoom.Name}.", this);
            }

            if (departure.InCombat)
                departure.FlagCombatMightBeResolved();

            onArrival?.Invoke();

            if (broadcast)
                _ = Soul.SendAsync(room.GetDescription(this, true));

            if (room.OnEnterEvent != null)
                room.OnEnterEvent(Soul);

            if (broadcast)
                _ = Soul.SendAsync(room.GetAdditionalRoomDescription(this));

            if (room.InCombat)
                room.EnableOrUpdateCombat(this, null);
        }

        public void GoToRoom(Room room)
        {
            GoToRoom(room, true);
        }



        public void BroadcastToSoulsInRoom(string message)
        {
            CurrentRoom.BroadcastToSoulsInRoom(this, message, null);
        }

        public void LookBackFromItem(Item fromItem)
        {
            if (fromItem == lookAt)
                LookBack();     
        }

        public void LookBack()
        {
            Prop? previous = LookedAt.RemoveLastItemAndGetNextItem();
            if (previous == null || !previous.IsInRoomOrIsRoom(CurrentRoom) ||
                (previous is Character target && !CurrentRoom.Characters.Contains(target)))
                ResetLookAt();
            else
                SetLookAt(previous);
        }

        public void SetLookAt(Prop prop)
        {
            var oldTarget = lookAt as Character;
            lookAt = prop;
            if (LookedAt.Count == 0 || LookedAt.GetAt(LookedAt.Count - 1) != prop)
                LookedAt.Add(prop);

            if (Soul?.IsDaemon != false)
                return;

            if (prop is Character target && target != this)
                _ = Soul.SendAsync($"$[targetpanelenable]$[setTargetName]{target.NameWithTitle()}$[setTargetNameEnd]{target.TargetHpMessage}");
            else if (oldTarget != null && oldTarget != this)
                _ = Soul.SendAsync("$[targetpaneldisable]");
        }

        [JsonIgnore]
        public Prop? LookAt
        {
            get { return lookAt; }
        }
        public void ResetLookAt()
        {
            LookedAt = new ThreadSafeList<Prop>();
            SetLookAt(CurrentRoom);         
        }

        public List<Character> LivingGroupMembers()
        {
            var members = GetGrouping()?.Props.OfType<Character>() ?? new[] { this };
            return members.Where(c => !c.Dead && c.CurrentRoom == CurrentRoom).ToList();
        }

        public void ConsumeCorpse(bool consumeMeat = false)
        {
            if (consumeMeat)
            {
                Item? meat = Inventory.Items.FirstOrDefault(i =>
                    i.Name == Names.GraveRatMeat && i.IsBodyPartOf == Id);
                if (meat != null)
                    DestroyHeldItem(meat);
            }
            EmptyInventoryOnGround();
            
            if (UniqueName)
            {
                if (NPC || Soul.Socket != null)
                {
                    Item soulstone = ConsumableList.Soulstone(this);
                    CurrentRoom.AddItem(soulstone);
                    soulstone.MoveToGroup(this);
                }
            }

            RemoveFromCurrentRoom();
        }

        public void EmptyInventoryOnGround()
        {
            foreach(Item item in Inventory.Items)
            {
                MoveHeldItemToGround(item);
            }
            foreach(Item item in EquippedItems.Values)
            {
                MoveHeldItemToGround(item);
            }
        }

        public void MoveHeldItemToGround(Item item)
        {
            DropItem.RemoveItemFromCharacter(this, item);
            CurrentRoom.AddItem(item);
            item.MoveToGroup(this);
        }

        public void RemoveFromCurrentRoom()
        {
            if (CurrentRoom != null)
            {
                foreach (Character viewer in GetCharactersLookingAt())
                    if (viewer != this && viewer.Soul?.IsDaemon == false)
                        viewer.ResetLookAt();
                RemoveFromCurrentGrouping();
                CurrentRoom.Characters.Remove(this);
            }
        }

        public string StatsToString()
        {
            return
                "Name: " + Name + "\n\n" +

                "Kindred: " + Kindred + "\n" +
                "Gender: " + Description(Gender) + "\n\n" +

                "Health Points: " + HP + "\n\n" +

                $"Strength: {Strength} ({GetModifer(Ability.Strength).ToString("+0;-#;+0")})" + "\n" +
                $"Dexterity: {EffectiveDexterity} ({GetModifer(Ability.Dexterity).ToString("+0;-#;+0")})" + "\n" +
                $"Constitution: {Constition} ({GetModifer(Ability.Constitution).ToString("+0;-#;+0")})" + "\n" +
                $"Intelligence: {Intelligence} ({GetModifer(Ability.Intelligence).ToString("+0;-#;+0")})" + "\n" +
                $"Wisdom: {Wisdom} ({GetModifer(Ability.Wisdom).ToString("+0;-#;+0")})" + "\n" +
                $"Charisma: {Charisma} ({GetModifer(Ability.Charisma).ToString("+0;-#;+0")})";
        }

        private int EffectiveDexterity => Dexterity + GetAllEffectsIncludingFeatsAndBuffs().Sum(e => e.DexterityBonus);

        public int GetModifer(Ability ability)
        {
            switch (ability)
            {
                case Ability.Strength: return CalculateModifer(Strength);
                case Ability.Dexterity: return CalculateModifer(EffectiveDexterity);
                case Ability.Constitution: return CalculateModifer(Constition);
                case Ability.Intelligence: return CalculateModifer(Intelligence);
                case Ability.Wisdom: return CalculateModifer(Wisdom);
                case Ability.Charisma: return CalculateModifer(Charisma);
            }

            throw new Exception($"Ability not found: {Description(ability)}.");
        }

        public int GetModifer(Skill skill)
        {
            Ability ability = SkillNumber.GetRelatedAbility(skill);

            Skills.TryGetValue(skill, out int modifier);
            modifier += GetModifer(ability);
            foreach (string feat in Feats)
                if (World.Feats.SkillModifiers.TryGetValue(feat, out var bonuses))
                    modifier += bonuses.GetValueOrDefault(skill);

            return modifier;
        }

        public bool HasUsedMoveOnProp(Move move)
        {
            if (move.Prop == null)
                throw new ArgumentNullException(nameof(move.Prop), $"Move {move.Description} has no Prop.");

            return HasUsedMoveOnProp(move.GetObjectName(), move.Prop);
        }

        public bool HasUsedMoveOnProp(string moveClassName, Prop prop)
        {
            if (UsedMovesOnProp.ContainsKey(prop))
            {
                return UsedMovesOnProp[prop].Contains(moveClassName);
            }
            return false;
        }

        public void RegisterUsedMoveOnProp(Move move)
        {
            if (move.Prop == null || move.Repeatable)
                return;

            if (!UsedMovesOnProp.ContainsKey(move.Prop))
            {
                UsedMovesOnProp.Add(move.Prop, new ThreadSafeList<string>());
            }
            
            UsedMovesOnProp[move.Prop].Add(move.GetObjectName());
        }

        public void TryEnableCombat()
        {
            if (EnableCombatWith == null)
                return;
            EnableCombat(EnableCombatWith);
            EnableCombatWith = null;
        }

        public void EnableCombat(ToxicRelationship toxicRel)
        {
            Character aggressor = this;
            Character victim = toxicRel.ToxicCharacter;
            if (toxicRel.ToxicCharacterIsInitiator)
            {
                aggressor = toxicRel.ToxicCharacter;
                victim = this;
            }

            bool betrayal = aggressor.Faction == victim.Faction;
            if (betrayal && (!toxicRel.IsAttack || aggressor == victim))
                return;

            // The attack has resolved. Witnesses see the affiliations and standing before betrayal.
            if (toxicRel.IsAttack)
                foreach (Character witness in CurrentRoom.Characters)
                    if (!witness.Dead)
                        witness.RunOnAfterAttackEvents(aggressor, victim);

            if (!betrayal && InCombat && toxicRel.ToxicCharacter.InCombat)
                return;

            if (betrayal)
            {
                Character expelled = victim.LeaderId == aggressor.Id ? victim : aggressor;
                Faction former = expelled.Faction;
                expelled.LeaveParty();
                if (expelled.Faction == former)
                    expelled.Faction = NewPersonalFaction(expelled.Name);

                string fate = expelled.Faction.Name == expelled.Name
                    ? $"is expelled from {former.Name}"
                    : $"returns to {expelled.Faction.Name}";
                CurrentRoom.BroadcastToSoulsInRoom(
                    $"{aggressor.Name} betrays {victim.Name}! {expelled.Name} {fate}.");
            }

            RelationshipStatus relStatus = aggressor.GetRelationshipStatus(victim);
            if (relStatus == RelationshipStatus.good)
                aggressor.ModifyRelationshipTo(victim, -10);
            else if (relStatus == RelationshipStatus.neutral)
                aggressor.ModifyRelationshipTo(victim, -5);

            CurrentRoom.EnableOrUpdateCombat(this, toxicRel.ToxicCharacter);
        }

        public bool IsHostileTowards(Character character)
        {
            Relationship relationship = GetRelationShipTo(character);

            return relationship.IsHostile() || character.Flags.Any(f =>
                f.Type == FlagKey.Stole && f.FactionKey is FactionKey faction && Faction.KeyIs(faction));
        }

        public Relationship GetRelationShipTo(Character character)
        {
            Relationship? rel = Program.WorldSoul.Relationships.FirstOrDefault(rel =>
                                                                (rel.Faction1 == this.Faction && rel.Faction2 == character.Faction) ||
                                                                (rel.Faction1 == character.Faction && rel.Faction2 == this.Faction));
            if (rel == null)
                rel = Relationship.CreateNew(Faction, character.Faction);

            return rel;
        }

        public void AddRelatedRelationshipToCombat(Character enemy)
        {
            Relationship relationship = GetRelationShipTo(enemy);

            if (!CurrentRoom.RelationshipsInHostileCombat.Contains(relationship))
                CurrentRoom.RelationshipsInHostileCombat.Add(relationship);
        }

        public bool WillFight(Character enemy)
        {
            return enemy != this && (!Soul.IsDaemon || GetPersonalRelationship(enemy) < 3)
                && IsInHostileCombatWith(enemy);
        }

        public bool IsInHostileCombatWith(Character enemy)
        {
            Relationship? relationship = CurrentRoom.RelationshipsInHostileCombat.FirstOrDefault(rel =>
                                                                ((rel.Faction1 == this.Faction && rel.Faction2 == enemy.Faction) ||
                                                                (rel.Faction1 == enemy.Faction && rel.Faction2 == this.Faction)));

            if (relationship == null)
                return false;

            return true;
        }

        public RelationshipStatus GetRelationshipStatus(Character relChar)
        {
            Relationship relationship = GetRelationShipTo(relChar);
            return relationship.GetStatus();
        }

        private Gender RollGender()
        {
            int dieRollSum = Roll(2, 20).Sum();

            if (dieRollSum <= 20)
            {
                return Gender.Male;
            }
            else if (dieRollSum <= 39)
            {
                return Gender.Female;
            }
            else
            {
                return Gender.DualSoul;
            }
        }

        public bool PropTargetIsValid(Move move)
        {
            if (move.Prop == null)
                return true;

            return PropTargetIsValid(move, move.Prop);

        }
        public bool PropTargetIsValid(Move move, Prop? target)
        {
            if (target == null)
                return true;

            if (ValidPropTargetException(move, target))
                return true;

            if (target is Item && ((Item)target).HeldByCharacter() == this)
                return true;

            bool outOfReach = false;

            if (target.IsHidden())
                outOfReach = true;
            else if (move.PropPosition != null && move.PropPosition != target.GetPropPosition())
                outOfReach = true;
            else if (!target.IsInRoomOrIsRoom(CurrentRoom))
                outOfReach = true;
            else if (move.Range == RangeType.CloseSingleTarget && IsInGroupWith(target) == false)
                outOfReach = true;

            if (outOfReach)
            {
                _ = Soul.SendAsync($"{target.Name} is not there anymore.");
                move.EnablesCombat = false;
                LookBack();
                return false;
            }
            return true;
        }

        private bool ValidPropTargetException(Move move, Prop target)
        {
            if (move is RoomChange)
                return true;

            return false;
        }

        public bool AttackTargetIsWithinReach(Character characterToAttack, RangeType rangeType)
        {
            bool withinReach = true;
            if (characterToAttack.IsHidden())
            {
                _ = Soul.SendAsync($"{characterToAttack.Name} is nowhere to be seen.");
                withinReach = false;
            }
            else if (rangeType == RangeType.RangeSingleTarget && characterToAttack.CurrentRoom != CurrentRoom)
            {
                _ = Soul.SendAsync($"{characterToAttack.Name} is nowhere to be seen.");
                withinReach = false;
            }
            else if (rangeType == RangeType.CloseSingleTarget && IsInGroupWith(characterToAttack) != true)
            {
                _ = Soul.SendAsync($"{characterToAttack.Name} has slipped out of reach...");
                withinReach = false;
            }

            return withinReach;
        }

        public bool HasPointLight()
        {
            foreach(Effect effect in GetAllEffectsIncludingFeatsAndBuffs())
            {
                if (effect.LightPointerModifer >= Light.Dim)
                    return true;
            }
            return false;
        }

        public List<Effect> GetAllEffectsIncludingFeatsAndBuffs()
        {
            List<Effect> allEffects = Effects.ToList();
            foreach(string featName in Feats)
            {
                Feat? feat = World.Feats.GetWithoutMoves(featName, Soul);
                if (feat != null)
                {
                    allEffects.AddRange(feat.Effects);
                }
            }
            foreach(BuffDebuff buffDebuff in BuffDebuffs)
            {
                if (buffDebuff.Effect != null)
                    allEffects.Add(buffDebuff.Effect);
            }
            return allEffects;
        }

        public void AddFeat(FeatKey key)
        {
            Feats.Add(Description(key));
        }

        public bool HasFeat(FeatKey key)
        {
            return Feats.Contains(Description(key));
        }


        #region AI

        public void ExecuteAIGoalAndTryEnambleCombat()
        {
            ExecuteAiGoal();
            TryEnableCombat();
        }

        public void ExecuteAiGoal()
        {
            if (Dead)
                return;

            if (!Goals.Any()) 
                return;

            Goal currentGoal = Goals.Peek();
            
            Dictionary<Goal, GoalAction>? goalActions;
            Behavior.goalActionsByBehaviorKey.TryGetValue(BehaviorKey, out goalActions);
            if (goalActions == null)
                return;

            GoalAction? goalAction;
            goalActions.TryGetValue(currentGoal, out goalAction);
            if (goalAction == null)
                return;

            BehaviorResult result = goalAction.Action(this);
            if (result == BehaviorResult.Completed)
            {
                Goals.Pop();
                if (goalAction.OnCompleted.HasValue)
                {
                    Goals.Push(goalAction.OnCompleted.Value);
                }
            }
            else if (result == BehaviorResult.CantComplete)
            {
                if (goalAction.PopOnCantComplete)
                    Goals.Pop();
                if (goalAction.OnCantComplete.HasValue)
                {
                    Goals.Push(goalAction.OnCantComplete.Value);
                }
            }
        }

        public BehaviorResult AI_MoveToDarkSpot(bool preferAwayFromExits = false)
        {
            if (preferAwayFromExits && CurrentRoom.Exits.Any(exit => IsInGroupWith(exit) == true))
            {
                Item? shelter = CurrentRoom.Items.FirstOrDefault(item =>
                    !item.IsPickupable() && !item.IsHidden() && item.GetLightState(null) == Light.Darkness &&
                    !CurrentRoom.Exits.Any(exit => item.IsInGroupWith(exit) == true));
                if (shelter != null)
                {
                    _ = new MoveTo(Soul, shelter).Execute(Soul);
                    return BehaviorResult.Completed;
                }
            }

            if (GetLightState(null) == Light.Darkness)
                return BehaviorResult.Completed;

            List<Item> darkSpots = CurrentRoom.Items.Where(i => i.GetLightState(null) == Light.Darkness && i.DynamicDescription).ToList();
            if (darkSpots.Any())
            {
                _ = new MoveTo(Soul, darkSpots[GetRandomInt(darkSpots.Count)]).Execute(Soul);
                return BehaviorResult.Completed;
            }

            return BehaviorResult.CantComplete;
        }

        public BehaviorResult AI_ExitRoom()
        {
            List<Exit> relevantExits = CurrentRoom.Exits.Where(e => e.State.IsOpen).ToList();

            if (!relevantExits.Any())
                return BehaviorResult.CantComplete;

            // Prefer open exits that don't lead back to LastRoom
            List<Exit> forwardExits = relevantExits.Where(e => e.GoToRoom != LastRoom).ToList();

            // If there are forward exits, pick one; otherwise, fall back to any open exit
            List<Exit> candidateExits = forwardExits.Any() ? forwardExits : relevantExits;

            // Approaching an exit and crossing it take separate updates.
            Exit? nearbyExit = candidateExits.FirstOrDefault(exit => IsInGroupWith(exit) == true);
            return AI_ExitRoom(nearbyExit ?? candidateExits[GetRandomInt(candidateExits.Count)]);
        }

        private BehaviorResult AI_ExitRoom(Exit exit)
        {
            if (IsInGroupWith(exit) == false)
            {
                _ = new MoveTo(Soul, exit).Execute(Soul);
                return BehaviorResult.Inprogress;
            }

            _ = new RoomChange(Soul, exit).Execute(Soul);
            return BehaviorResult.Completed;
        }

        public void JoinParty(Character leader)
        {
            OriginalFaction ??= Faction;
            Faction = leader.Faction;
            LeaderId = leader.Id;
        }

        public void LeaveParty()
        {
            LeaderId = null;
            Faction = OriginalFaction ?? Faction;
            OriginalFaction = null;
        }

        public Character? FindLeader()
        {
            if (LeaderId == null)
                return null;

            return CurrentRoom.Characters.FirstOrDefault(c => c.Id == LeaderId)
                ?? Program.WorldSoul.Rooms.Values.SelectMany(room => room.Characters)
                    .FirstOrDefault(c => c.Id == LeaderId);
        }

        public BehaviorResult AI_Follow(Character leader, bool moveToLeader)
        {
            if (CurrentRoom != leader.CurrentRoom)
                return AI_TravelTo(leader.CurrentRoom);

            if (!moveToLeader || IsInGroupWith(leader) == true)
                return BehaviorResult.Completed;

            _ = new MoveTo(Soul, leader).Execute(Soul);
            return BehaviorResult.Inprogress;
        }

        public BehaviorResult AI_TravelTo(Room destination)
        {
            if (CurrentRoom == destination)
                return BehaviorResult.Completed;

            // Find the first exit on the shortest open route. Take just one action per update.
            var visited = new HashSet<Room> { CurrentRoom };
            var pending = new Queue<(Room room, Exit? firstExit)>();
            pending.Enqueue((CurrentRoom, null));
            while (pending.TryDequeue(out var step))
            {
                foreach (Exit exit in step.room.Exits)
                {
                    if (!exit.State.IsOpen || exit.IsHidden() || !visited.Add(exit.GoToRoom))
                        continue;

                    Exit firstExit = step.firstExit ?? exit;
                    if (exit.GoToRoom == destination)
                    {
                        AI_ExitRoom(firstExit);
                        return BehaviorResult.Inprogress;
                    }
                    pending.Enqueue((exit.GoToRoom, firstExit));
                }
            }
            return BehaviorResult.CantComplete;
        }

        public BehaviorResult AI_Prey()
        {
            //add food


            List<Character> deadBodies = CurrentRoom.Characters.Where(c => c.Dead && !c.IsHidden()).ToList();
            if (deadBodies.Any())
            {
                List<Character> closeDeadBodies = deadBodies.Where(c => c.IsInGroupWith(this) == true).ToList();
                if (closeDeadBodies.Any())
                {
                    int randomIndex = new Random().Next(closeDeadBodies.Count);
                    Character closeDeadBody = closeDeadBodies[randomIndex];

                    _ = new EatCorpse(Soul, closeDeadBody).Execute(Soul);
                    return BehaviorResult.Completed;
                }
                else
                {
                    int randomIndex = new Random().Next(deadBodies.Count);
                    Character deadBody = deadBodies[randomIndex];

                    _ = new MoveTo(Soul, deadBody).Execute(Soul);
                    return BehaviorResult.Inprogress;
                }
            }

            List<Character> prey = CurrentRoom.Characters
                .Where(c => c != this && !c.Dead && !c.IsHidden() &&
                    (c.BehaviorKey == BehaviorKey.GraveRat || !c.Types.Any(t => Types.Contains(t))))
                .ToList();



            if (!prey.Any())
                return BehaviorResult.CantComplete;

            Character? preyCloseBy = prey.FirstOrDefault(c => c.IsInGroupWith(this) == true);
            if (preyCloseBy == null)
            {
                preyCloseBy = prey[GetRandomInt(prey.Count)];
                _ = new MoveTo(Soul, preyCloseBy).Execute(Soul);
                return BehaviorResult.Inprogress;
            }
            _ = new MeleeAttack(Soul, preyCloseBy).Execute(Soul);
            return BehaviorResult.Inprogress;

        }

        #endregion

    }
}
