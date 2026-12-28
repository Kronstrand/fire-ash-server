using System.Text.Json.Serialization;
using fire_ash_server.Enums;

namespace fire_ash_server
{
    internal class Flag
    {
        [JsonInclude] public FlagKey Type;
        [JsonInclude] public FactionKey? FactionKey;
        [JsonInclude] public string? RoomKey;
        [JsonInclude] public string? PropId;
        [JsonInclude] public int Count;
        [JsonInclude] public DateTime Time;
        public Flag() { }

        public Flag(FlagKey type, string propId)
        {
            Type = type;
            PropId = propId;
            Time = DateTime.UtcNow;
        }

        public Flag(FlagKey type, FactionKey faction, string roomKey)
        {
            Type = type;
            FactionKey = faction;
            RoomKey = roomKey;
            Time = DateTime.UtcNow;
        }
    }
}
