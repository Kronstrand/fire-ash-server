using System.Collections.Concurrent;
using System.Diagnostics.Eventing.Reader;
using fire_ash_server.Moves;
using fire_ash_server.Props;
using fire_ash_server.World;

namespace fire_ash_server
{
    internal class WorldTick()
    {
        public ConcurrentQueue<Action> WorldQueue = new();

        private bool runningRooms = true;
        private bool runningWorldLoop = true;
        public DateTime LastTurn = DateTime.UtcNow;
        public DateTime LastLifeGain = DateTime.UtcNow;
        public DateTime lastWorldSave = DateTime.UtcNow;

        /*
        public void StartWorldEventQueue()
        {
            Thread loopThread = new Thread(() =>
            {
                while (runningWorldLoop)
                {
                    if(WorldQueue.TryDequeue(out var action))
                    {
                        action(); // executes in order
                    }
                    else
                        Thread.Sleep(1);
                }
            });
            loopThread.IsBackground = true;
            loopThread.Start();
        }
        */

        public void StartRoomsLoop(int tickMilliseconds = 1000)
        {
            Thread loopThread = new Thread(() =>
            {
                while (runningRooms)
                {
                    LastTurn = CheckIfNewTurn(LastTurn);

                    foreach (Room room in Program.WorldSoul.Rooms.Values)
                    {
                        room.Update?.Invoke();
                        if (Program.NewGlobalTurn)
                        {
                            foreach (Character character in room.Characters)
                                character.TickConditionsDown();
                        }

                        foreach (Character character in room.Characters.Where(c => c.Soul.IsDaemon).ToList())
                        {
                            if (character.Dead)
                            {
                                DateTime expiryTime = character.TimeOfDeath.AddMinutes(character.UniqueName ? 10000 : 20);

                                if (DateTime.UtcNow > expiryTime)
                                    character.ConsumeCorpse();
                            }

                            if (!character.InCombat)
                            {
                                character.Update?.Invoke();

                                Action<Character>? behavior;
                                Behavior.behaviors.TryGetValue(character.BehaviorKey, out behavior);
                                behavior?.Invoke(character);

                                if (!character.Dead)
                                {
                                    character.RespawnItems();
                                    if (DateTime.UtcNow > LastLifeGain.AddMinutes(1))
                                        character.GainLife(1);
                                }
                            }
                        }
                    }
                    if (DateTime.UtcNow > LastLifeGain.AddMinutes(1))
                        LastLifeGain = DateTime.UtcNow;

                    //AutomaticSave();

                    Thread.Sleep(tickMilliseconds);
                    Program.NewGlobalTurn = false;
                }
            });
            loopThread.IsBackground = true;
            loopThread.Start();
        }

        private void AutomaticSave()
        {
            // we need to make sure the world is pausing and not running anything, introduce a save checkpoint for each commbat and player loop
            if (DateTime.UtcNow > lastWorldSave.AddMinutes(5))
            {
                Console.WriteLine("Automatic world save...");

                SaveGameState.Save();

                lastWorldSave = DateTime.UtcNow;

                Console.WriteLine("Automatic world save complete.");
            }
        }

        private DateTime CheckIfNewTurn(DateTime lastTurn)
        {
            DateTime lastTurnPlusTurnTime = lastTurn.AddSeconds(Program.SecondsPerTurn);
            if (DateTime.UtcNow > lastTurnPlusTurnTime)
            {
                Program.NewGlobalTurn = true;
                return lastTurnPlusTurnTime;
            }

            return lastTurn;
        }

        public void StopWorldLoop()
        {
            runningWorldLoop = false;
        }

        public void StopRoomsLoop()
        {
            runningRooms = false;
            Program.NewGlobalTurn = false;
        }
    }
}
