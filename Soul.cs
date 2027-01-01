using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.Linq;
using System.Linq.Expressions;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Linq;
using fire_ash_server.Abstract_Entities;
using fire_ash_server.Dialogue;
using fire_ash_server.Enums;
using fire_ash_server.Moves;
using fire_ash_server.Moves.Attacks;
using fire_ash_server.Props;
using fire_ash_server.Props.Items;
using fire_ash_server.World;
using static fire_ash_server.Helpers;

namespace fire_ash_server
{
    internal class Soul
    {
        private Character? character;
        public Guid Id;
        public bool IsDaemon;
        public bool MenuMode;
        public ConcurrentDictionary<string, Move> AllPossibleMoves = new ConcurrentDictionary<string, Move>();
        public ConcurrentDictionary<string, Move> ShownPossibleMoves = new ConcurrentDictionary<string, Move>();
        public CancellationTokenSource CancelTokenSource = new CancellationTokenSource();
        public TaskCompletionSource<string>? Tcs;
        public bool NeedingInput = false;
        public string BufferText = "";
        public bool AddToBufferText = false;
        public int InventoryToolTip = 0;
        public bool CompletedGame = false;
        public Consumable? PlacedInSoulstone;

        public Soul() { }

        //public Soul(Socket soulSocket)
        public Soul(WebSocket soulSocket)
        {
            
            Id = Guid.NewGuid();
            Socket = soulSocket;
            AddToWorldSoul();
        }

        public Soul(Character character)
        {
            Id = Guid.NewGuid();
            Character = character;
            IsDaemon = true;
            AddToWorldSoul();
        }

        public WebSocket? Socket
        {
            get
            {
                Program.Sockets.TryGetValue(Id, out WebSocket? socket);
                return socket;
            }
            set
            {
                if (value == null)
                    Program.Sockets.Remove(Id, out WebSocket? socket);
                else
                    Program.Sockets[Id] = value;
            }
        }

        public Character Character
        {
            get
            {
                if (character == null) throw new ArgumentNullException(nameof(character), "Character cannot be null here..");
                return character;
            }
            set
            {
                character = value;
            }
        }

        public async Task ReceiveLoop()
        {
            try
            {
                while (true)
                {
                    string input = await ReceiveAsync();

                    // Capture and clear atomically to avoid races
                    var tcs = Interlocked.Exchange(ref Tcs, null);

                    if (tcs != null)
                    {
                        tcs.TrySetResult(input); // signal awaiting game logic
                    }
                    else
                    {
                        _ = SendInvalidInputAsync(); // input ignored, game not waiting
                    }
                }
            }
            catch (ClientDisconnectedException ex)
            {
                await BanishAsync();
            }
        }

        // Wait for the next input from the loop
        public Task<string> ReceiveFromLoop()
        {
            var tcs = new TaskCompletionSource<string>(
                TaskCreationOptions.RunContinuationsAsynchronously);

            Tcs = tcs;
            return tcs.Task;
        }

        // Stop / cancel waiting for input cleanly
        public void StopReceiveFromLoop()
        {
            var tcs = Interlocked.Exchange(ref Tcs, null);
            tcs?.TrySetCanceled(); // will throw OperationCanceledException to awaiters
        }

        public void InitToolTipCounters()
        {
            InventoryToolTip = 0;
        }

        public void AddToWorldSoul()
        {
            Program.WorldSoul.Souls.Add(this);
        }

        public async Task SendAsync(string messageToSend, bool isPersonal)
        {
            if (isPersonal)
                await SendAsync(messageToSend);
            else
                Character.CurrentRoom.BroadcastToSoulsInRoom(messageToSend);
        }

        /*public async Task SendAsync(string messageToSend)
        {
            await SendAsync(messageToSend, SendOption.None);
        }*/

        /*public async Task SendAsync(string messageToSend, SendOption sendOption)
        {
            if (Socket == null) //is probably daemon or disconnected
                return;

            messageToSend += "$[end]";

            byte[] buffer = Encoding.ASCII.GetBytes(messageToSend);

            await Socket.SendAsync(new ArraySegment<byte>(buffer, 0, buffer.Length), SocketFlags.None);
        }*/

        // Combat transitions and menus can originate from different game loops.
        private readonly SemaphoreSlim sendLock = new(1, 1);
        private readonly object combatStateLock = new();
        private bool combatActive;

        public void UpdateCombatState()
        {
            if (IsDaemon || character == null)
                return;

            lock (combatStateLock)
            {
                bool active = character.InCombat && !character.Dead && character.CurrentRoom.InCombat;
                if (active == combatActive)
                    return;

                combatActive = active;
                _ = SendAsync(active ? "$[combatstart]" : "$[combatend]");
            }
        }

        public async Task SendAsync(string messageToSend)
        {
            var socket = Socket;
            if (socket == null || socket.State != WebSocketState.Open)
                return;

            messageToSend += "$[end]";  // If you still want this custom protocol

            byte[] buffer = Encoding.UTF8.GetBytes(messageToSend);

            var segment = new ArraySegment<byte>(buffer);

            await sendLock.WaitAsync();
            try
            {
                if (socket.State == WebSocketState.Open)
                    await socket.SendAsync(segment, WebSocketMessageType.Text, endOfMessage: true, CancellationToken.None);
            }
            finally
            {
                sendLock.Release();
            }
        }

        public async Task SendPossibleMovesAsync()
        {
            UpdateCombatState();
            string possibleMoves = GetPossibleMovesAsString();
            await SendPossibleMovesAsync(possibleMoves);
        }

        public async Task SendPossibleMovesAsync(string possibleMoves)
        {
            if (possibleMoves == "")
                return;
            //await SendAsync("$[pm]" + possibleMoves + "$[pmend]", SendOption.None);
            await SendAsync("$[pm]" + possibleMoves + "$[pmend]");
        }

        public async Task SendInvalidInputAsync()
        {
            await SendAsync("$[invalid]");
        }

        public async Task SendChoiceFlagAsync()
        {
            await SendAsync("$[choice]");
        }

        public void CancelAndResetTokenSource()
        {
            CancelTokenSource.Cancel();
            CancelTokenSource = new CancellationTokenSource();
        }

        /*public async Task<string> ReceiveAsync()
        {
            if (Socket == null) throw new ArgumentNullException(nameof(Socket), "Socket cannot be null when sending to server");
            byte[] buffer = new byte[1024];

            CancelAndResetTokenSource();
            int received = await Socket.ReceiveAsync(new ArraySegment<byte>(buffer), SocketFlags.None, CancelTokenSource.Token);
            if (received == 0)
            {
                Console.WriteLine("Manually throw exception since connection closed.");
                throw new SocketException((int)SocketError.ConnectionAborted);
            }

            string messageReceived = Encoding.ASCII.GetString(buffer, 0, received);
            Console.WriteLine("Received: " + messageReceived);
            return messageReceived;
        }*/

        public async Task<string> ReceiveAsync()
        {
            if (Socket == null) throw new ArgumentNullException(nameof(Socket), "Socket cannot be null when receiving from server");

            byte[] buffer = new byte[1024];
            var bufferSegment = new ArraySegment<byte>(buffer);


            CancelAndResetTokenSource();
            Console.WriteLine($"WebSocket state before ReceiveAsync: {Socket.State}");
            WebSocketReceiveResult result = await Socket.ReceiveAsync(bufferSegment, CancelTokenSource.Token);

            // If 0 bytes received or connection closed
            if (result.MessageType == WebSocketMessageType.Close)
            {
                Console.WriteLine("Connection closed by the remote host.");
                throw new ClientDisconnectedException();
            }

            int received = result.Count;

            string messageReceived = Encoding.ASCII.GetString(buffer, 0, received);
            Console.WriteLine("Received: " + messageReceived);
            return messageReceived;
        }

        public async Task<bool> AwaitYesNo()
        {
            await SendChoiceFlagAsync();
            //string input = await ReceiveAsync();
            string input = await ReceiveFromLoop();
            await SendAsync(InputOk());
            input = input.ToLower();
            return (input == "y" || input == "yes");
        }

        public async Task<string> AwaitInput(bool SetChoiceFlag)
        {
            //await SendAsync($"Sending Choice flag next!");
            if (SetChoiceFlag)
                await SendChoiceFlagAsync();
            //string input = await ReceiveAsync();
            string input = await ReceiveFromLoop();
            await SendAsync(InputOk());
            return input;
        }

        public async void GeneratePossibleMoves()
        {
            if (CompletedGame)
            {
                AddExitGameMove(false);
                return;
            }

            if (Character.Dead)
                return;

            if (Character.SpeakingTo != null && Character.SpeakingTo.DialogueManager != null && Character.SpeakingTo.DialogueManager.Initiater == Character)
            {
                MenuMode = false;
                DialogueManager dialogueManager = Character.SpeakingTo.DialogueManager;
                DialogueNode currentNode = dialogueManager.CurrentNode;
                for (int i = currentNode.Choices.Count() - 1; i >= 0; i--)
                {
                    DialogueChoice choice = currentNode.Choices[i];
                    if (dialogueManager.ChoiceIsValid(choice))
                    {
                        AddPossibleSpeakChoice(i, choice, dialogueManager);
                    }
                }
                return;
            }
            if (MenuMode)
            {
                AddPossibleMove(new LookCharacterStats(this) { Hidden = false, Description = "Character" });
                AddPossibleMove(new LookInventory(this) { Hidden = false });
                AddPossibleMove(new Back(this) { Description = "Back", Action = () => Task.CompletedTask });
                return;
            }

            if (!IsDaemon)
                AddPossibleMove(new Move(MoveKey.mm.ToString(), "Menu Mode", () =>
                {
                    MenuMode = true;
                    return Task.CompletedTask;
                }) { Hidden = true, Type = MoveType.MinorAction });

            AddPossibleHiddenLookAtMove(Character);
            AddPossibleHiddenSayMove(Character);
            AddPossibleHiddenEmoteMove(Character);

            if (Character.LookAt is ItemPile openPile && (openPile.Group != Character.GetGrouping() ||
                openPile.Contents(Character).Count == 0))
                Character.LookBack();

            if (Character.LookAt != null)
            {
                AddPossibleMove(new LookAt(this));

                if (Character.LookAt is Character)
                {                  
                    Character lookAtCharacter = (Character)Character.LookAt;
                    if (lookAtCharacter.GetLightState(Character) != Light.Darkness)
                    {
                        bool? isInGroupWithTargert = Character.IsInGroupWith(Character.LookAt);

                        if (isInGroupWithTargert == false)
                        {
                            AddPossibleMove(new MoveTo(this, lookAtCharacter));
                        }
                        else if (lookAtCharacter.Dead && isInGroupWithTargert == true)
                        {
                            AddPossibleMove(new LookInventory(this, lookAtCharacter));
                            if (Character.HasItem(Names.Torch))
                                AddPossibleMove(new BurnCorpse(this, lookAtCharacter));
                        }

                        if (!Character.IsHidden() && isInGroupWithTargert == true)
                        {
                            if (!lookAtCharacter.Dead)
                            {
                                if (lookAtCharacter.DialogueManager != null && lookAtCharacter.CanSpeakHere())
                                    AddPossibleMove(new SpeakTo(this, lookAtCharacter));
                                if (lookAtCharacter.CanTradeWith(Character))
                                {
                                    AddPossibleMove(new BrowseGoods(this, lookAtCharacter));
                                    AddPossibleMove(new ShowItemsToSell(this, lookAtCharacter));
                                }
                            }
                        }
                    }
                }
                else if (Character.LookAt is Inventory)
                {
                    Inventory inventory = (Inventory)Character.LookAt;
                    Character? tagetCharacter = inventory.HeldByCharacter();
                    if (tagetCharacter != null)
                        foreach(KeyValuePair<InventorySlot, Item> SlotAndItem in tagetCharacter.EquippedItems)
                            AddPossibleMove(new LookAt(this, SlotAndItem.Value));

                    foreach (Item item in inventory.Items)
                    {
                        if (item is Coins && inventory.HeldBy == Character.TradingWith)
                            continue;
                        AddPossibleMove(new LookAt(this, item));
                    }
                }
                else if (Character.LookAt is Item && Character.LookAt is not ItemPile)
                {
                    Item item = (Item)Character.LookAt;

                    AddPossibleInvestigationOrLookMove(item);

                    if (Character.IsInGroupWith(item) == false && item.HeldByCharacter() == null && item.GetLightState(Character) != Light.Darkness && !item.Unreachable)
                        AddPossibleMove(new MoveTo(this, item));

                    if (Character.TradingWith != null && item.Sellable)
                    {
                        if (item.HeldByCharacter() == Character.TradingWith)
                            AddPossibleMove(new BuyItem(this, item, Character.TradingWith));
                        else if (item.HeldByCharacter() == Character)
                            AddPossibleMove(new SellItem(this, item, Character.TradingWith));
                    }

                    if (Read.CanRead(Character, item))
                        AddPossibleMove(new Read(this, item));

                    if (item.IsPickupable())
                    {
                        if (item.HeldByCharacter() != Character)
                            AddPossibleMove(new Grab(this, (Item)Character.LookAt)); //But you can pickup Props??
                        else
                        {
                            foreach (InventorySlot inventorySlot in item.CarriableByInventorySlots)
                            {
                                if (Character.EquippedItems.TryGetValue(inventorySlot, out var equippedItem) && equippedItem == item)
                                    AddPossibleMove(new Unequip(this, item, inventorySlot));
                                else
                                    AddPossibleMove(new Equip(this, item, inventorySlot));
                            }

                            if (item is Consumable)
                                AddPossibleMove(new Consume(this, (Consumable)item));
                            
                            AddPossibleMove(new DropItem(this, item));
                        }
                    }

                    foreach(Effect effect in item.EquipEffects)
                        AddPossibleMove(new LookEffectDescription(this, effect.Name));
                }
                else if (Character.LookAt is Room)
                {
                    Room lookAtRoom = (Room)Character.LookAt;
                    AddPossibleInvestigationOrLookMove(lookAtRoom);
                    foreach (Character otherChar in lookAtRoom.Characters.Where(character =>
                                                                    character != Character && 
                                                                    !character.IsHidden() && 
                                                                    character.GetLightState(Character) != Light.Darkness))
                    {
                        AddPossibleMove(new LookAt(this, otherChar));
                    }
                }

                Light characterLookAtLightSate = Character.LookAt.GetLightState(Character);
                bool lookAtWithLight = !(characterLookAtLightSate == Light.Darkness && !Character.HasPointLight());
                if (lookAtWithLight)
                {
                    foreach (Move move in Character.LookAt.moves)
                    {
                        if (IsValidCloseSingleTargetMove(move) && move.IsValid(this))
                            AddPossibleUnusedMove(move.CreatePossibleMove(this, Character.LookAt));
                    }
                }
                if (lookAtWithLight && Character.LookAt is not Inventory)
                {
                    IEnumerable<Item> items = Character.LookAt switch
                    {
                        Room room => ItemPile.ForRoom(room, Character),
                        ItemPile pile => pile.Contents(Character),
                        _ => Character.LookAt.Items.Where(item => !item.IsHidden())
                    };
                    foreach (Item item in items)
                    {
                        bool isClose = true;
                        if (item.HeldBy == Character.CurrentRoom)
                        {
                            isClose = item is ItemPile pile
                                ? pile.Group != null && pile.Group == Character.GetGrouping()
                                : Character.IsInGroupWith(item) != false;
                        }

                        if (isClose)
                        {
                            AddPossibleInvestigationOrLookMove(item);

                            if (item is not ItemPile && item.HeldByCharacter() == null)
                            {
                                Grab grabMove = new Grab(this, item);
                                grabMove.Hidden = true;
                                AddPossibleMove(grabMove);
                            }
                        }
                        else if ((!isClose && item.Unreachable) || (item.DynamicDescription && item.GetLightState(character) == Light.Darkness && Character.HasPointLight()))
                        {
                            AddPossibleMove(new LookAt(this, item));
                        }
                        else if (!item.Unreachable)
                            if (item.DynamicDescription || item.GetLightState(character) != Light.Darkness)
                                AddPossibleMove(new MoveTo(this, item));
                    }
                }
                //looking at darkness with flashlight to see all props in group
                if (Character.LookAt.GetLightState(null, false) == Light.Darkness && Character.HasPointLight())
                {
                    Grouping? group = Character.LookAt.GetGrouping();
                    if (group != null)
                    {
                        foreach (Prop prop in group.Props)
                        {
                            if (Character.LookAt == prop)
                                continue;

                            AddPossibleMove(new LookAt(this, prop));
                        }
                    }                    
                }
            }

            foreach (string featKey in Character.Feats)
            {
                Feat? feat = Feats.Get(featKey, this, Character.LookAt);
                if (feat == null) continue;

                foreach (Move move in feat.Moves)
                {
                    if (move.IsValid(this) && IsValidCloseSingleTargetMove(move))
                    {
                        if (move is Attack && Character.LookAt is Character && Character.GetRelationShipTo((Character)Character.LookAt).GetStatus() == RelationshipStatus.good)
                            AddPossibleMove(move, true);
                        else
                            AddPossibleMove(move, false);
                    }
                }
            }

            foreach(Consumable consumable in Character.Inventory.Items.Where(i => i is Consumable))
            {
                Consume consume = new Consume(this, consumable);
                consume.Hidden = true;
                AddPossibleMove(consume);
            }

            //Exits in current room
            foreach (Exit exit in Character.CurrentRoom.Exits.Where(exit => !exit.IsHidden()))
            {                           
                if (Character.IsInGroupWith(exit) == true)
                {
                    if (Character.LookAt == Character.CurrentRoom) // or force (todo)
                        AddPossibleMove(new LookAt(this, exit));

                    if (exit.State.IsOpen && RoomChange.CanTraverseInCurrentLight(Character, exit))
                    {
                        if (ReferenceEquals(Character.LookAt, exit))
                        {
                            if (!Character.InCombat)
                                AddPossibleMove(new RoomChange(this, exit));
                            else
                            {
                                int countedEnemies = Character.CurrentRoom.Characters.Where(c => c.InCombat && c.LookAt == Character && c.IsInHostileCombatWith(Character)).Count();
                                int DC = 10 + countedEnemies;

                                SkillCheck flee = new SkillCheck(
                                    this,
                                    exit,
                                    MoveKey.f.ToString(),
                                    $"Flee combat and enter {exit.GoToRoom.Name}.",
                                    new SkillNumber(Skill.Acrobatics, DC),
                                    isPersonal: false,
                                    async (Soul s) =>
                                    {
                                        RoomChange roomChange = new RoomChange(this, exit);
                                        await roomChange.Action();
                                        return "";
                                    },
                                    failFunc: null);
                                flee.IsMovement = true;
                                flee.MoveDuration = 2000;
                                AddPossibleMove(flee);
                            }
                        }
                    }
                }
                else if (ReferenceEquals(Character.LookAt, Character.CurrentRoom))
                {
                    if (exit.DynamicDescription || exit.GetLightState(Character) != Light.Darkness)
                        AddPossibleMove(new MoveTo(this, exit));
                }
            }

            //stop trading
            if (Character.TradingWith != null && Character.LookAt is Inventory)
                AddPossibleMove(new StopBrowseGoods(this));

            //Back..
            AddPossibleBackMove();

            //inventory
            AddPossibleMove(new LookInventory(this));
            //journal
            //AddPossibleMove(new CheckJournal(this));

            //char stats
            AddPossibleMove(new LookCharacterStats(this));

            AddExitGameMove(true);

            //AddPossibleMove(new SaveGameState(this));
            //AddPossibleMove(new LoadGameState(this));
        }

        private void AddExitGameMove(bool hidden)
        {
            Move exitGameMove = new Move("x", "Exit Game", async () =>
            {
                await SendAsync("Do you really want to quit? (y/n)");
                if (await AwaitYesNo())
                    await SendAsync("$[quit]");
                else
                    await SendAsync("You decide to press on.");
            });
            exitGameMove.Hidden = hidden;
            AddPossibleMove(exitGameMove);
        }

        public void AddPossibleHiddenLookAtMove(Character character)
        {
            LookAt lookAtMe = new LookAt(this, character);
            lookAtMe.Hidden = true;
            AddPossibleMove(lookAtMe);
        }

        public void AddPossibleHiddenSayMove(Character character)
        {
            Say sayMove = new Say(this, character);
            sayMove.Hidden = true;
            AddPossibleMove(sayMove);
        }

        public void AddPossibleHiddenEmoteMove(Character character)
        {
            Emote emoteMove = new Emote(this, character);
            emoteMove.Hidden = true;
            AddPossibleMove(emoteMove);
        }

        private void AddPossibleSpeakChoice(int i, DialogueChoice choice, DialogueManager dialogueManager)
        {
            AddPossibleMove(
                    new Move(
                        "" + i + 1,
                        choice.Text,
                        async () =>
                        {
                            if (dialogueManager.Initiater != Character)
                                return;
                            if (!dialogueManager.SpeakingCharacter.CanSpeakHere())
                            {
                                dialogueManager.EndSpeakWith();
                                return;
                            }
                            dialogueManager.SetCurrentNodeBasedOnChoice(choice);
                            dialogueManager.SpeakCurrentNode();
                        }
                        ));
        }

        private void AddPossibleBackMove()
        {

            if (AllPossibleMoves.ContainsKey(MoveKey.q.ToString())) //avoid mulitiple back-like moves
                return;

            int lookedAtIndex = Character.LookedAt.Count - 1;
            if (!(lookedAtIndex > 0 && Character.LookAt != null))
                return;
            
            if (Character.TradingWith != null && Character.LookAt == Character.TradingWith.Inventory)
                return;

            AddPossibleMove(new Back(this));
        }

        private void AddPossibleInvestigationOrLookMove(Prop prop)
        {
            Light propLightState = prop.GetLightState(Character);
        
            if (propLightState != Light.Darkness)
            {
                if (prop.HasHiddenProps() && AddPossibleUnusedMove(new Investigate(this, prop)))
                    return;
            }

            if (!(prop is Room))
            {
                if (!prop.DynamicDescription && propLightState == Light.Darkness)
                    return;
                if (prop.DynamicDescription && propLightState == Light.Darkness && !Character.HasPointLight())
                    return;
            }

            if (prop != Character.LookAt)
                AddPossibleMove(new LookAt(this, prop));
        }

        public string GetPossibleMovesAsString()
        {
            return string.Join("\n", ShownPossibleMoves
                .Where(kvp => !kvp.Value.Hidden)
                .OrderBy(kvp => int.Parse(kvp.Key))
                .Select(kvp => kvp.Value is Back or StopBrowseGoods
                    ? $"{kvp.Value.Key}) {kvp.Value.Description}"
                    : $"{kvp.Key.ToUpper()}) {kvp.Value.Description}"));
        }

        public bool IsValidCloseSingleTargetMove(Move move)
        {
            if (move.Range == RangeType.CloseSingleTarget)
            {
                if (Character.LookAt == null)
                    return false;
                if (Character.IsInGroupWith(Character.LookAt) != true)
                    return false;
            }
            return true;
        }

        public async Task<Move?> ReceiveAndHandleMoveAsync(bool execute, int? DelayInSeconds)
        {
            if (Socket == null)
                return null;

            while (true)
            {
                string input;

                if (DelayInSeconds.HasValue)
                {
                    var receiveTask = ReceiveFromLoop();
                    var timeoutTask = Task.Delay(TimeSpan.FromSeconds(DelayInSeconds.Value));

                    var completedTask = await Task.WhenAny(receiveTask, timeoutTask);

                    if (completedTask == timeoutTask)
                    {
                        await SendAsync("$[cancel]");
                        await SendAsync("The moment has passed.");

                        return null;
                    }

                    input = await receiveTask;
                }
                else
                {
                    input = await ReceiveFromLoop();
                }

                input = input.ToLower();

                Move? moveToExecute = GetMoveFromInput(input);
                if (moveToExecute != null)
                {
                    if (execute)
                        await moveToExecute.Execute(this);
                    await SendAsync(InputOk());
                    return moveToExecute;
                }
                else
                {
                    if (Socket == null)
                        return moveToExecute;
                    await SendInvalidInputAsync();
                }
            }
        }
        /*
        public async Task<Move?> ReceiveAndHandleMoveAsync(bool execute)
        {
            if (Socket == null)
                return null;

            while (true)
            {
                //string input = await ReceiveAsync();
                string input = await ReceiveFromLoop();
                input = input.ToLower();

                Move? moveToExecute = GetMoveFromInput(input);
                if (moveToExecute != null)
                {
                    if (execute)
                        await moveToExecute.Execute(this);
                    await SendAsync(InputOk());
                    return moveToExecute;
                }
                else
                {
                    if (Socket == null)
                        return moveToExecute;
                    await SendInvalidInputAsync();
                }
            }
        }*/

        private Move? GetMoveFromInput(string input)
        {
            string restOfMessage = "";
            if (input.Length >= 3)
            {
                int commandEnd = input.IndexOf(' ');
                if (commandEnd > 0)
                {
                    string command = input[..commandEnd].ToLowerInvariant();
                    if (command == MoveKey.s.ToString() || command == MoveKey.e.ToString())
                    {
                        restOfMessage = input[(commandEnd + 1)..];
                        input = command;
                    }
                }
            }

            string loweredInput = input.ToLower();

            //s Tralalal
            if (AllPossibleMoves.ContainsKey(loweredInput))
            {
                Move move = AllPossibleMoves[loweredInput];
                move.Payload = restOfMessage;
                return move;
            }
            if (ShownPossibleMoves.ContainsKey(loweredInput))
            {
                Move move = ShownPossibleMoves[loweredInput];
                move.Payload = restOfMessage;
                return move;
            }
            return null;
        }

        public void ClearMoves()
        {
            AllPossibleMoves.Clear();
            ShownPossibleMoves.Clear();
        }

        public async Task SendAndReceiveMoveOutOfCombatAsync()
        {
            try
            {
                if (Character.InCombat) return;
                await SendPossibleMovesAsync();
                if (Character.InCombat) 
                    throw new OperationCanceledException();
                await ReceiveAndHandleMoveAsync(true, null);
            }
            catch (OperationCanceledException)
            {
                Console.WriteLine($"{Character.Name} loop was interrupted by combat.");
                return;
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                await BanishAsync();
            }
        }

        public bool AddPossibleUnusedMove(Move move)
        {
            if (!move.Repeatable && Character.HasUsedMoveOnProp(move))
                return false;

            AddPossibleMove(move);
            return true;
        }

        public void AddPossibleMove(Move move)
        {
            AddPossibleMove(move, false);
        }

        public void AddPossibleMove(Move move, bool forceHide)
        {
            if (move.IsMovement && Character.HasCondition(Condition.Rooted)) return;
            if (!move.AllowedInCombat && Character.CurrentRoom.InCombat) return;
            if (Character.TradingWith != null)
            {
                if (!move.AllowedInTrade) return;
                if (move.Hidden && !(move is LookInventory) && !(move is Say) && !(move is Emote)) return;
                if (forceHide) return;
            }

            string possibleMoveKey = move.GetCompleteMoveKey();

            int number = 0;
            string loweredPossibleMoveKey = possibleMoveKey.ToLower();
            string moveKey;
            while (true)
            {
                moveKey = loweredPossibleMoveKey;

                if (number > 0)
                    moveKey += "#" + number;

                if (ReferenceEquals(AllPossibleMoves.GetOrAdd(moveKey, move), move)) //if object was added
                    break;

                number++;
            }

            if (move.Hidden || forceHide)
                return;

            int key = ShownPossibleMoves.Count() + 1;
            ShownPossibleMoves.GetOrAdd(key.ToString(), move);
        }

        public async Task MoveCharToRoomAndSendDescriptionAsync(RoomKey roomKey)
        {
            Room goToRoom = Program.WorldSoul.Rooms[Description(roomKey)];
            await MoveCharToRoomAndSendDescriptionAsync(goToRoom);
        }
        public async Task MoveCharToRoomAndSendDescriptionAsync(Room goToRoom)
        {         
            Character.GoToRoom(goToRoom);
        }

        public Move? DaemonChoosesNextMove()
        {
            Random rnd = new Random();

            var enemies = Character.CurrentRoom.Characters.Where(c => c != Character && c.InCombat &&
                !c.Dead && Character.IsInHostileCombatWith(c)).ToList();
            var targets = enemies.Where(Character.WillFight).ToList();
            if (enemies.Count > 0 && targets.Count == 0)
            {
                string who = enemies.Count == 1 ? enemies[0].Name : "any of them";
                Character.BroadcastToSoulsInRoom($"{Character.Name} hesitates, unwilling to strike {who}.");
                return null;
            }

            if (Character.LookAt is Character target && targets.Contains(target))
            {
                var relevantAttackMoves = AllPossibleMoves.Where(x =>
                    ((x.Value is Attack || x.Value is MoveTo) && x.Value.Prop is Character enemy && targets.Contains(enemy))
                    || x.Value is Consume).ToDictionary();
                if (relevantAttackMoves.Count > 0)
                {
                    while (true)
                    {
                        Move chosenMove = relevantAttackMoves.ElementAt(rnd.Next(relevantAttackMoves.Count)).Value;
                        if (chosenMove is Consume)
                        {
                            Random rand = new Random();
                            double roll = rand.NextDouble(); // Generates a random number between 0.0 and 1.0

                            if (roll <= 0.75) // 75% chance to skip consumable move
                                continue;

                            if (chosenMove.Prop != null)
                            {
                                if (chosenMove.Prop.Name == ConsumableList.BearTrapName)
                                {
                                    continue;
                                }
                                else if (chosenMove.Prop.Name == ConsumableList.HealingPotionName)
                                {
                                    if (Character.CurrentHP >= (Character.HP - Character.CurrentHP)) //only choose move if HP is below %50
                                        continue;
                                }
                                else if (chosenMove.Prop.Name == ConsumableList.ScrollofEntanglementName)
                                {
                                    if (Character.lookAtBeforeInventory is Character)
                                    {
                                        bool? isCloseTo = Character.IsInGroupWith(Character.lookAtBeforeInventory);
                                        if (isCloseTo == true || isCloseTo == null)
                                            continue;
                                    }
                                }
                            }
                        }

                        return chosenMove;
                    }
                }
            }

            var lookMoves = AllPossibleMoves.Values.Where(move =>
                move is LookAt && move.Prop is Character enemy && targets.Contains(enemy)).ToList();
            if (lookMoves.Count > 0)
                return lookMoves[rnd.Next(lookMoves.Count)];
            //try return back as last option
            foreach (KeyValuePair<string, Move> kvp in AllPossibleMoves)
            {
                if (kvp.Key == MoveKey.q.ToString())
                    return kvp.Value;
            }
            return null;

        }

        /*public void Banish()
        {
            IsDaemon = true;

            if (Socket != null)
            {
                Socket.Shutdown(SocketShutdown.Both);
                Socket.Close();
                Socket = null;
            }
            Console.WriteLine("Soul has been banished.");
        }*/
        public async Task BanishAsync()
        {
            //IsDaemon = true;
            if (!Character.Dead)
            {
                Character.Dies($"{Character.Name} collapses, their soul departing from their body, beyond the reach of this world.\n\n");
            }

            if (Socket != null)
            {
                
                if (PlacedInSoulstone != null)
                {
                    Program.WorldSoul.SoulstonedCharacters.TryRemove(PlacedInSoulstone.CharacterId, out Character? removedCharacter);
                    Item soulstone = PlacedInSoulstone;
                    soulstone.ReplaceItem(ConsumableList.SoulstoneDust());
                    PlacedInSoulstone = null;                  
                }
                

                try
                {
                    // Gracefully close the WebSocket connection
                    await Socket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Soul banished", CancellationToken.None);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error closing WebSocket: {ex.Message}");
                }
                finally
                {
                    Socket.Dispose();
                    Socket = null;
                }
            }
            Console.WriteLine("Soul has been banished.");
        }
    }

    public class ClientDisconnectedException : Exception
    {
        public ClientDisconnectedException()
            : base("Client disconnected.")
        {
        }
    }
}
