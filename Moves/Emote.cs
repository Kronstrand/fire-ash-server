using System.Threading.Tasks;
using fire_ash_server.Enums;
using fire_ash_server.Props;

namespace fire_ash_server.Moves
{
    internal class Emote : Move
    {
        public Emote(Soul soul, Character targetCharacter) : base(MoveKey.e.ToString(), "Emote")
        {
            Type = MoveType.MinorAction;
            AllowedInTrade = true;
            Action = () =>
            {
                soul.Character.BroadcastToSoulsInRoom($"{soul.Character.Name} {Payload}");
                return Task.CompletedTask;
            };
        }
    }
}
