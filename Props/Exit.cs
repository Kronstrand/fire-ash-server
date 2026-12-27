using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Runtime.CompilerServices;
using fire_ash_server.Abstract_Entities;
using fire_ash_server.Enums;

namespace fire_ash_server.Props
{
    internal class Exit : Prop
    {
        [JsonIgnore]    public Room GoToRoom;
        [JsonInclude]   public string GoToRoomKey;
        [JsonIgnore]    public Room? LocatedInRoom;
        [JsonIgnore]    public ExitState State;
        [JsonIgnore]    private ThreadSafeList<EventKey> OnBeforeExitEvents = new();
        [JsonIgnore]    private ThreadSafeList<EventKey> OnBeforeExitEventsToBeRemoved = new();

        public Exit() { }

        //to be deleted
        public Exit(string description, Room room) : base(CreateName(room), description, CreateName(room) + "-" + Guid.NewGuid().ToString())
        {
            WorldProp = true;
            GoToRoom = room;
            GoToRoomKey = room.RoomKey;
            State = new ExitState("PersistenceNotSupported");

        }
        //to be deleted
        public Exit(string context, string description, Room room) : base(CreateName(room), description, CreateName(room) + "-" + Guid.NewGuid().ToString())
        {
            WorldProp = true;
            GoToRoom = room;
            GoToRoomKey = room.RoomKey;
            ContextDescription = context;
            State = new ExitState("PersistenceNotSupported");
        }
        public Exit(string description, Room room, string id) : base(CreateName(room), description, id)
        {
            WorldProp = true;
            GoToRoom = room;
            GoToRoomKey = room.RoomKey;
            State = new ExitState(id);
        }
        public Exit(string context, string description, Room room, string id) : base(CreateName(room), description, id)
        {
            WorldProp = true;
            GoToRoom = room;
            GoToRoomKey = room.RoomKey;
            ContextDescription = context;
            State = new ExitState(id);
        }

        public void AddOnBeforeExitEvent(EventKey key, bool runOnce)
        {
            OnBeforeExitEvents.Add(key);
            if (runOnce)
                OnBeforeExitEventsToBeRemoved.Add(key);
        }

        public Task<bool> RunOnBeforeExitEvents(Soul soul)
        {
            return Events.RunEvents(soul, this, OnBeforeExitEvents, OnBeforeExitEventsToBeRemoved, stopOnSuccess: true);
        }

        public ExitState GetStateForSave()
        {
            State.OnBeforeExitEvents = OnBeforeExitEvents.ToList();
            State.OnBeforeExitEventsToBeRemoved = OnBeforeExitEventsToBeRemoved.ToList();
            return State;
        }

        public void RestoreState(ExitState state)
        {
            State = state;
            OnBeforeExitEvents = new ThreadSafeList<EventKey>(state.OnBeforeExitEvents);
            OnBeforeExitEventsToBeRemoved = new ThreadSafeList<EventKey>(state.OnBeforeExitEventsToBeRemoved);
        }

        private static string CreateName(Room room)
        {
            return $"Entrance to {room.Name}";
        }
    }
}
