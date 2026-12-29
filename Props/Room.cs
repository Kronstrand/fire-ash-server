using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.SqlTypes;
using System.Diagnostics;
using System.Linq;
using System.Linq.Expressions;
using System.Net.Http.Headers;
using System.Reflection;
using System.Reflection.Metadata.Ecma335;
using System.Runtime.Serialization;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using fire_ash_server.Abstract_Entities;
using fire_ash_server.Enums;
using fire_ash_server.Moves;
using fire_ash_server.Props.Items;
using fire_ash_server.World;
using static fire_ash_server.Helpers;

namespace fire_ash_server.Props
{
    internal class Room : Prop
    {
        [JsonIgnore]    private string roomKey;

        [JsonInclude]   public string RoomKey 
                        {
                            get => roomKey;
                            set
                            {
                                roomKey = value;
                                Program.WorldSoul.AddRoom(this); //adding in deserialization
                            }
                        }
        [JsonIgnore]    public ThreadSafeList<Character> Characters = new ThreadSafeList<Character>();
        [JsonPropertyName("Characters")]
        [JsonInclude]   public List<Character> CharactersSerializable
                        {
                            get => Characters.Where(c => c.Soul?.IsDaemon == true).ToList(); //exclude players
                            set => Characters = new ThreadSafeList<Character>(value);
                        }



        //[JsonIgnore] public ThreadSafeList<Item> ItemsInRoom = new ThreadSafeList<Item>();




        [JsonIgnore]    public ThreadSafeList<Grouping> Groupings = new ThreadSafeList<Grouping>(); 
        [JsonPropertyName("Groupings")]
        [JsonIgnore]   public List<Grouping> GroupingsSerializable //To Do
        {
                            get => Groupings.ToList();
                            set => Groupings = new ThreadSafeList<Grouping>(value);
                        }

        [JsonIgnore]    public ThreadSafeList<Relationship> RelationshipsInHostileCombat = new ThreadSafeList<Relationship>();
        
        [JsonPropertyName("RelationshipsInHostileCombat")]
        [JsonInclude]   public List<Relationship> RelationshipsInHostileCombatSerializable
                        {
                            get => RelationshipsInHostileCombat.ToList();
                            set => RelationshipsInHostileCombat = new ThreadSafeList<Relationship>(value);
                        }

        [JsonIgnore]    public ThreadSafeList<Exit> Exits = new ThreadSafeList<Exit>();
        
        [JsonPropertyName("Exits")]
        [JsonInclude]   public List<Exit> ExitsSerializable
                        {
                            get => Exits.ToList();
                            set => Exits = new ThreadSafeList<Exit>(value);
                        }

        [JsonIgnore]    public Action<Soul>? OnEnterEvent;
        [JsonIgnore]    public bool InCombat;
        [JsonIgnore]    private bool TestCombatResolved;
        [JsonIgnore]    public bool AddCombatantsInCombatLoop;

        public Room() 
        {
        }

        public Room(string roomKey,string name, string description) : base(name, description, roomKey)
        {
            WorldProp = true;
            RoomKey = roomKey;
            Light = Light.Dim;
            Program.WorldSoul.AddRoom(this);
        }
        public Room(string roomKey, string name, string description, bool skipAddToRoom) : base(name, description, roomKey)
        {
            WorldProp = true;
            RoomKey = roomKey;
            Light = Light.Dim;
            if (!skipAddToRoom)
                Program.WorldSoul.AddRoom(this);
        }

        public Room(RoomKey roomKey, string name, string description) : this(Description(roomKey), name, description)
        {
        }

        public Room(string name, string description) : this(name, name, description)
        {
        }

        public List<Prop> GetPropsInRoom()
        {
            return Characters.Cast<Prop>().ToList()
                .Concat(Items.Cast<Prop>()).ToList()
                .Concat(Exits.Cast<Prop>()).ToList();
        }

        public void AddExit(Exit exit)
        {
            Exits.Add(exit);
            exit.LocatedInRoom = this;
        }
        public string GetAdditionalRoomDescription(Character lookingCharacter)
        {
            if (GetLightState(lookingCharacter) == Light.Darkness)
                return "";

            string description = "";

            List<Exit> exitList = Exits.Where(e => !e.IsHidden()).ToList();
            for (int i = 0; i < exitList.Count; i++)
            {
                if (i != 0)
                    description += ".\n\n";//"; ";

                string exitDescription = exitList[i].GetDescription(lookingCharacter, false);

                if (i != exitList.Count - 1)
                    description += RemoveLastDot(exitDescription); //not last exit
                else
                    description += exitDescription; //last exit
            }
            
            string charactersAsString = ListPropsAsString(lookingCharacter);
            if (charactersAsString != "")
            {
                if (description != "")
                    description += "\n\n";
                description += charactersAsString;
            }
                
            string restOfItemsAsString = ListRestOfItemsAsString(lookingCharacter);
            if (restOfItemsAsString != "")
            {
                if (description != "")
                    description += "\n\n";
                description += restOfItemsAsString;
            }

            return description;
        }

        private string ListRestOfItemsAsString(Character lookingCharacter)
        {
            List<string> outputStrings = new List<string>();
            string output = "";
            string stringContext = "the ground";

            var groups = lookingCharacter.CurrentRoom.Groupings.Where(g => g.GetLightState(lookingCharacter) != Light.Darkness);
            foreach (Grouping group in groups)
            {
                bool characterFound = false;
                List<Prop> unpickupable = new List<Prop>();
                List<Item> itemsToPick = new List<Item>();
                foreach (Prop prop in group.Props.Where(p => !p.IsHidden()))
                {
                    if (prop is Character && prop != lookingCharacter)
                    {
                        characterFound = true;
                    }
                    else if (prop is Item)
                    {
                        if (prop.IsPickupable())
                            itemsToPick.Add((Item)prop);
                        else
                            unpickupable.Add(prop);
                    }
                    else if (prop is Exit)
                    {
                        unpickupable.Add(prop);
                    }
                }

                if (!characterFound && itemsToPick.Any())
                {
                    if (itemsToPick.Count >= ItemPile.Minimum)
                        outputStrings.Add(unpickupable.Any()
                            ? $"A pile of items lies beside {unpickupable.First().Name}"
                            : "A pile of items lies on the ground");
                    else if (!unpickupable.Any())
                    {
                        if (itemsToPick.Count == 1)
                            outputStrings.Add($"{itemsToPick.First().Name} lies by itself on {stringContext}");
                        else
                            outputStrings.Add($"{ListToString(itemsToPick)} lie on the ground");
                    }
                    else
                    {
                        outputStrings.Add($"Besides {unpickupable.First().Name} lies " + ListToString(itemsToPick));
                    }
                }
            }
           

            if (lookingCharacter.CurrentRoom.GetLightState(lookingCharacter) != Light.Darkness)
            {
                List<Item> ungroupedItems = lookingCharacter.CurrentRoom.Items.Where(i => i.IsPickupable() && i.GetGrouping(lookingCharacter.CurrentRoom) == null && !i.IsHidden()).ToList();

                if (ungroupedItems.Count >= ItemPile.Minimum)
                    outputStrings.Add("A pile of items lies on the ground");
                else if (ungroupedItems.Count == 1)
                    outputStrings.Add($"{ungroupedItems.First().Name} lies by itself on {stringContext}");
                else if (ungroupedItems.Count > 1)
                    outputStrings.Add($"{ListToString(ungroupedItems)} lies scattered on {stringContext}");
            }

            for (int i = 0; i < outputStrings.Count; i++)
            {
                output += outputStrings[i];
                if (i == outputStrings.Count - 1)
                    output += ".";
                else
                    output += "; ";
            }

            return output;
        }
        

        private string ListItemsAsString(Character lookingCharacter, Grouping? grouping, out bool IsSingular)
        {
            if (grouping == null)
            {
                IsSingular = false;
                return "";
            }

            List<Item> items = lookingCharacter.CurrentRoom.Items.Where(e => !e.IsHidden() && e.IsPickupable() && e.GetGrouping(lookingCharacter.CurrentRoom) == grouping).ToList();

            if (items.Count >= ItemPile.Minimum)
            {
                IsSingular = true;
                return "a pile of items";
            }
            IsSingular = items.Count == 1 && !items[0].IsPlural;

            return ListToString(items);
        }

        private string ListPropsAsString(Character lookingCharacter)
        {
            List<Tuple<Prop?, List<Character>>> groupedCharactersByProp = new List<Tuple<Prop?, List<Character>>>();

            List<Character> allGroupedCharacters = new List<Character>();
 
            foreach (Grouping grouping in Groupings)
            {
                Prop? stageItem = null;
                List<Character> groupedCharacters = new List<Character>();
                bool groupIsShroudedInDarkness = grouping.GetLightState(lookingCharacter) == Light.Darkness;
                foreach (Prop prop in grouping.Props)
                {
                    if (groupIsShroudedInDarkness)
                    {
                        if (prop is Character)
                            if (!Equals((Character)prop, lookingCharacter))
                                allGroupedCharacters.Add((Character)prop);
                        continue;
                    }

                    if (!prop.IsPickupable() && stageItem == null && !prop.IsHidden())
                        if (prop is Item || prop is Exit)
                                stageItem = prop;


                    if (prop is Character)
                        if (!Equals((Character)prop, lookingCharacter))
                        {
                            allGroupedCharacters.Add((Character)prop);
                            if (!prop.IsHidden())
                                groupedCharacters.Add((Character)prop);
                        }
                        else
                            stageItem = prop;

                }
                if (groupedCharacters.Any())
                    groupedCharactersByProp.Add(Tuple.Create(stageItem, groupedCharacters));
            }

            List<Character> ungroupedcharacters = Characters.Where(c => !allGroupedCharacters.Contains(c)).ToList();
            List<GroupedCountedProp> groupedCountedProps = new List<GroupedCountedProp>();
            foreach (Tuple<Prop?, List<Character>> propCharacters in groupedCharactersByProp)
            {

                GroupedCountedProp groupedCountedProp = new GroupedCountedProp(propCharacters.Item1);
                groupedCountedProp.Group = propCharacters.Item2[0].GetGrouping(this);
                groupedCountedProps.Add(groupedCountedProp);

                foreach(Character groupedCharacter in propCharacters.Item2)
                {
                    groupedCountedProp.AddToCountedCharacters(groupedCharacter);
                }
            }

            if (ungroupedcharacters.Any())
            {
                GroupedCountedProp groupedCountedProp = new GroupedCountedProp(null);
                foreach (Character character in ungroupedcharacters)
                {
                    if (Equals(character, lookingCharacter))
                        continue;
                    if (character.GetLightState(lookingCharacter) == Light.Darkness)
                        continue;
                    if (character.IsHidden())
                        continue;

                    groupedCountedProp.AddToCountedCharacters(character);
                }
                if (groupedCountedProp.CountedCharacters.Count > 0)
                    groupedCountedProps.Add(groupedCountedProp);
            }

            if (groupedCountedProps.Count() < 1)
                return "";

            int numberOfItems = 0;
            int outerLoopCounter = 0;

            string output = "As you look around you see";     
            foreach (GroupedCountedProp groupedCountedProp in groupedCountedProps)
            {
                outerLoopCounter++;
                int i = 0;
                numberOfItems = groupedCountedProp.CountedCharacters.Count();
                output += " ";
                foreach (KeyValuePair<string, CountedCharacter> countedName in groupedCountedProp.CountedCharacters)
                {

                    string name = countedName.Key;

                    bool isLastItem = false;
                    //first item
                    if (i == 0)
                    {
                        output += GetCountedElement(countedName.Value, name);
                        if (numberOfItems == 1)
                            isLastItem = true;
                    }
                    //not last item
                    else if (i + 1 != numberOfItems && numberOfItems != 1)
                    {
                        output += $", {GetCountedElement(countedName.Value, name)}";

                    }
                    //last item
                    else
                    {
                        output += $", and {GetCountedElement(countedName.Value, name)}";
                        isLastItem = true;

                    }

                    if (isLastItem)
                    {
                        if (groupedCountedProp.Prop == lookingCharacter)
                            output += " close at hand";
                        else if (groupedCountedProp.Prop != null)
                            output += " at the " + groupedCountedProp.Prop.Name;
                        else if (groupedCountedProp.Prop == null)
                            output += $" unaccompanied";

                        bool isSingular;
                        string itemsAsString = ListItemsAsString(lookingCharacter, groupedCountedProp.Group, out isSingular);
                        if (itemsAsString != "")
                        {
                            string lies = isSingular ? "lies" : "lie";
                            output += $" where on the ground {lies} " + itemsAsString;
                        }

                        if (outerLoopCounter != groupedCountedProps.Count())
                            output += ';';
                        else
                            output += '.';
                    }
                    
                    i++;
                }
            }
            return output;
        }

        private string AddAtThe(string? groupName)
        {
            if (groupName != null)
                return " at the " + groupName;
            return "";
        }
        

        public void FlagCombatMightBeResolved()
        {
            if (InCombat)
                TestCombatResolved = true;
        }
        public bool TestCombatReslovedIsFlagged()
        {
            return TestCombatResolved;
        }

        public void EnableOrUpdateCombat(Character enabledBy, Character? enemy)
        {
            if (enemy != null)
            {
                enabledBy.AddRelatedRelationshipToCombat(enemy);
            }

            AddHostileRelationshipsToCombat();

            bool addedLivingCharacter = false;

            List<Faction> factionsInCombat = GetFactionInCombat();
            foreach (Character character in Characters)
            {
                if (character.InCombat || character.IsHidden() || !factionsInCombat.Contains(character.Faction))
                    continue;

                character.InCombat = true;
                if (InCombat)
                    character.Soul.UpdateCombatState();

                if (character != enabledBy && !character.Dead)
                    addedLivingCharacter = true;            

                if (character.Soul.IsDaemon)
                    if (character.IsInHostileCombatWith(enabledBy))
                        character.SetLookAt(enabledBy);
            }
            AddCombatantsInCombatLoop = true;

            if (InCombat)
                return;
            else if (!InCombat && !addedLivingCharacter) //targets are dead and combat is resolved (before it started)
            {
                _ = DisableCombat(false);
                return;
            }

            enabledBy.BroadcastToSoulsInRoom("Combat breaks out...");
            _ = RunCombatLoopForRoom(enabledBy);
        }

        private List<Faction> GetFactionInCombat()
        {
            List<Faction> factionsInCombat = new List<Faction>();

            foreach (Relationship relationship in RelationshipsInHostileCombat)
            {
                if (!factionsInCombat.Contains(relationship.Faction1))
                    factionsInCombat.Add(relationship.Faction1);

                if (!factionsInCombat.Contains(relationship.Faction2))
                    factionsInCombat.Add(relationship.Faction2);
            }

            return factionsInCombat;
        }

        private void AddHostileRelationshipsToCombat()
        {
            List<Faction> factionsAlive = Characters.Where(c => !c.Dead)
                                    .Select(c => c.Faction)
                                    .Distinct()
                                    .ToList();

            foreach (Relationship relationship in Program.WorldSoul.Relationships)
            {
                if (factionsAlive.Contains(relationship.Faction1) && factionsAlive.Contains(relationship.Faction2))
                {
                    if (!relationship.IsHostile())
                        continue;

                    if (!RelationshipsInHostileCombat.Contains(relationship))
                        RelationshipsInHostileCombat.Add(relationship);
                }
            }
        }

        public async Task DisableCombat(bool broadcast)
        {
            bool combatStarted = InCombat;
            var participants = Characters.Where(c => c.InCombat).ToList();
            InCombat = false;

            if (broadcast)
            {
                BroadcastToSoulsInRoom($"Combat is resolved.");
            }
            foreach (Character character in participants)
            {
                character.InCombat = false;
                character.Soul.UpdateCombatState();
            }
            
            Console.WriteLine("Combat has ended.");
            if (!combatStarted)
                return;

            var survivors = participants.Where(c => !c.Dead).ToList();
            foreach (Character character in survivors)
                await character.RunOnAfterCombatEvents(survivors);
        }

        private bool CombatIsResolved()
        {
            var charactersInCombat = Characters.Where(c => c.InCombat && !c.Dead).ToList();
            var factionsInCombat = charactersInCombat.Select(c => c.Faction).Distinct().ToList();

            // Collect all relevant relationships once
            var relevantRelationships = RelationshipsInHostileCombat
                .Where(r => factionsInCombat.Contains(r.Faction1) || factionsInCombat.Contains(r.Faction2))
                .ToList();

            // Check each character and their opposing factions
            foreach (var character in charactersInCombat)
            {
                foreach(Relationship rel in relevantRelationships.Where(r =>
                        (r.Faction1 == character.Faction && factionsInCombat.Contains(r.Faction2)) ||
                        (r.Faction2 == character.Faction && factionsInCombat.Contains(r.Faction1))))
                {
                    if (rel.Faction1 != rel.Faction2)
                        return false;
                    else
                        if (charactersInCombat.Any(c => c != character && c.Faction == rel.Faction1)) //makes sure he is not just fighting himself
                            return false;
                }
            }

            return true;
        }

        private List<Character> GetOrderedCombatants(Dictionary<Character, int> initiativeRolls)
        {
            List<Character> combatCharacters = Characters.Where(c => c.InCombat && !c.Dead).ToList();
            if (combatCharacters.Count == 0)
                return new List<Character>();

            foreach (Character character in combatCharacters)
            {
                if (!initiativeRolls.ContainsKey(character))
                {
                    initiativeRolls.Add(character, character.RollInitiative());
                }
            }

            return combatCharacters.OrderByDescending(character => initiativeRolls[character]).ToList();
        }

        private void BroadcastInitiative(List<Character> orderedCombatChars, List<Character> xOrderedCombatChars, Dictionary<Character, int> initiativeRolls, bool firstRound)
        {
            string initiative = "Initiative:";
            foreach (Character combatChar in orderedCombatChars)
            {
                int roll = initiativeRolls[combatChar];
                initiative += $"\n";
                if (roll < 10)
                    initiative += $" {roll}  {combatChar.Name}";
                else 
                    initiative += $"{roll} {combatChar.Name}";
                if (!firstRound && !xOrderedCombatChars.Contains(combatChar))
                    initiative += " (Joined combat)";
            }
            BroadcastToSoulsInRoom(initiative);
        }

        public async Task RunCombatLoopForRoom(Character enabledBy)
        {
            Character? initiater = enabledBy;
            InCombat = true;
            foreach (Character participant in Characters.Where(c => c.InCombat))
                participant.Soul.UpdateCombatState();

            Dictionary<Character, int> initiativeRolls = new Dictionary<Character, int>();
            List<Character> orderedCombatChars = new List<Character>();
            List<Character> activeOrderedCombatCharsInRound = new List<Character>();
            AddCombatantsInCombatLoop = true;
            int round = 1;
            while (InCombat)
            {
                if (AddCombatantsInCombatLoop)
                {
                    orderedCombatChars = GetOrderedCombatants(initiativeRolls);
                    if (orderedCombatChars.Count <= 1)
                        if (CombatIsResolved())
                        {
                            bool shouldBroadcast = round > 1;
                            await DisableCombat(shouldBroadcast);
                            return;
                        }

                    AddCombatantsInCombatLoop = false;

                    if(round == 1)
                        foreach(Character combatCaracter in orderedCombatChars)
                        {
                            if (combatCaracter != initiater)                        
                                await combatCaracter.Interrupt();
                        }
                    
                    foreach (Character tradingCharacterNotInCombat in Characters.Where(c => c.TradingWith != null && !c.InCombat))
                    {
                        if (tradingCharacterNotInCombat != initiater)
                            await tradingCharacterNotInCombat.Interrupt();
                    }
                    initiater = null;

                    BroadcastInitiative(orderedCombatChars, activeOrderedCombatCharsInRound, initiativeRolls, (round == 1));
                    activeOrderedCombatCharsInRound = orderedCombatChars;

                }

                Console.WriteLine($"Combat round {round} in room {Name}.");
                foreach (Character character in orderedCombatChars)
                {
                    Console.WriteLine(character.Name + " is in combat.");
                }

                foreach (Character character in orderedCombatChars)
                {
                    // Capture once for the whole turn, including minor actions and skipped turns.
                    var conditionsAtTurnStart = character.BuffDebuffs.ToHashSet();
                    bool skipLoop = false;
                    bool playerTurnBroadcasted = false;
                    
                    bool ActionUsed = false;
                    int movesUsedForTurn = 0;
                    while (!ActionUsed && character.InCombat && character.CurrentRoom == this)
                    {
                        character.Soul.ClearMoves();
                        character.Soul.GeneratePossibleMoves();

                        character.BroadcastActiveConditions();
                        if (character.HasCondition(Condition.Stunned) || character.Soul.ShownPossibleMoves.Count == 0)
                        {
                            ActionUsed = true;
                            skipLoop = true;
                        }

                        Console.WriteLine($"{character.Name} has {character.Soul.ShownPossibleMoves.Count} moves");
                        if (!skipLoop)
                        {
                            Move? nextMove = null;
                            if (!character.Soul.IsDaemon)
                            {
                                try
                                {
                                    await character.Soul.SendPossibleMovesAsync();
                                    if (!playerTurnBroadcasted)
                                    {
                                        BroadcastToSoulsInRoom($"{character.Name} has the initiative...");
                                        playerTurnBroadcasted = true;
                                    }
                                    nextMove = await character.Soul.ReceiveAndHandleMoveAsync(false, 18);
                                    ActionUsed = await ExecuteCombatAction(character, nextMove);
                                    character.TryEnableCombat();
                                }
                                catch (OperationCanceledException)
                                {
                                    Console.WriteLine($"{character.Name} combat loop was interrupted by player loop.");
                                    //do nothing, this should rarely happen. (if ever)
                                }
                                catch (Exception ex)
                                {
                                    Console.WriteLine(ex.ToString());
                                    await character.Soul.BanishAsync();
                                }
                            }
                            else
                            {
                                nextMove = character.Soul.DaemonChoosesNextMove();
                                if (nextMove != null && nextMove.Type != MoveType.MinorAction)
                                    await Task.Delay(1000);
                                ActionUsed = await ExecuteCombatAction(character, nextMove);
                                character.TryEnableCombat();
                            }

                            if (nextMove != null)
                            {
                                if (nextMove.MoveDuration != null)
                                    await Task.Delay((int)nextMove.MoveDuration);
                                else if (nextMove.Type == MoveType.Action)
                                    await Task.Delay(6000);
                                //else
                                    //await Task.Delay(1000);
                            }
                        }
                        movesUsedForTurn++;
                        if (movesUsedForTurn > 12)
                        {
                            _ = character.Soul.SendAsync("To many moves used this turn...");
                            Console.WriteLine($"{character} used to many moves this combat turn: {movesUsedForTurn }.");
                            break;
                        }
                    }
                    if (character.CurrentRoom == this)
                        character.TickConditionsDown(conditionsAtTurnStart);

                    if (TestCombatReslovedIsFlagged())
                    {
                        if (CombatIsResolved())
                        {
                            await DisableCombat(true);
                            return;
                        }
                        else
                        {
                            TestCombatResolved = false;
                        }
                    }
                    
                }
                Console.WriteLine($"Combat round {round} Finished.");
                round++;
                Thread.Sleep(10);
            }
        }

        private async Task<bool> ExecuteCombatAction(Character character, Move? move)
        {          
            if (move == null)
                return true;

            //character.Soul.Execute(ref move);
            await move.Execute(character.Soul);
            
            bool actionUsed = (move.Type != MoveType.MinorAction);

            return actionUsed;
        }

        public void BroadcastToSoulsInRoom(string message)
        {
            BroadcastToSoulsInRoom(null, message, null);
        }

        public void BroadcastToSoulsInRoom(string message, Character? excludeChar)
        {
            BroadcastToSoulsInRoom(null, message, excludeChar);
        }

        public void BroadcastToSoulsInRoom(Character? character, string message, Character? excludeChar)
        {
            if (character != null)
            {
                string? buffer;
                if (Program.WorldSoul.ThreadBufferText.TryGetValue(Thread.CurrentThread, out buffer) && !string.IsNullOrEmpty(buffer))
                {
                    message = buffer + message;
                    RemoveBufferTextForThread();
                    Console.WriteLine("Buffer used and cleared at " + DateTime.UtcNow);
                }
                else
                    Console.WriteLine("send without buffer at " + DateTime.UtcNow);

                if (character.IsHidden())
                {
                    _ = character.Soul.SendAsync(message);
                    return;
                }
            }

            foreach (Character characterInRoom in Characters)
            {
                if (excludeChar == characterInRoom)
                    continue;

                if (characterInRoom.Soul != null)
                {
                    _ = characterInRoom.Soul.SendAsync(message);
                }
            }
        }

        public Prop? GetBaseLevelPropById(string id)
        {
            foreach(Character character in Characters)
                if(character.Id == id) return character;
            foreach(Exit exit in Exits)
                if(exit.Id == id) return exit;
            foreach(Item item in Items)
                if(item.Id == id) return item;
            
            return null;
        }

        public int GetCharacterCount(string name)
        {
            return Characters.Count(c => c.Name == name);
        }

        public void CreateRespawningMonster(Func<Character> monsterFactory, int minMinutes, int maxMinutes,
            int maxSpawns, Prop? moveToProp, BehaviorKey? roamingBehavior = null)
        {
            DateTime nextSpawn = DateTime.UtcNow;
            string rootName = monsterFactory.Method.Name;

            Update += () =>
            {
                void ScheduleNextSpawn()
                {
                    nextSpawn = DateTime.UtcNow.AddMinutes(
                        GetRandomInt(maxMinutes - minMinutes + 1) + minMinutes
                    );
                }

                if (DateTime.UtcNow < nextSpawn)
                    return;

                // Roaming monsters still count towards the cap when away from their spawn room.
                IEnumerable<Character> population = roamingBehavior != null
                    ? Program.WorldSoul.Rooms.Values.SelectMany(room => room.Characters)
                    : Characters;
                int count = population.Count(c => !c.Dead && c.Soul.IsDaemon &&
                    (roamingBehavior != null ? c.BehaviorKey == roamingBehavior : c.Name.Contains(rootName)));
                if (count >= maxSpawns)
                {
                    ScheduleNextSpawn();
                    return;
                }

                Character monster = monsterFactory();

                monster.GoToRoom(this);
                if (moveToProp != null)
                    monster.MoveToGroup(moveToProp);

                ScheduleNextSpawn();
            };
        }
    }
}
