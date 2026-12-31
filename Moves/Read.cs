using fire_ash_server.Enums;
using fire_ash_server.Props;
using fire_ash_server.Props.Items;

namespace fire_ash_server.Moves
{
    internal class Read : Move
    {
        public static bool CanRead(Character reader, Item item)
        {
            if (item.ReadText == null)
                return false;

            if (item.HeldByCharacter() is Character owner)
                return owner == reader;

            return item.IsInRoomOrIsRoom(reader.CurrentRoom) && reader.IsInGroupWith(item) == true &&
                !item.IsHidden() && !item.Unreachable && item.GetLightState(reader) != Light.Darkness;
        }

        public Read(Soul soul, Item item) : base(MoveKey.rd.ToString(), $"Read {item.Name}.", item)
        {
            Action = () =>
            {
                if (!CanRead(soul.Character, item))
                    return soul.SendAsync("You can no longer read that here.");

                return soul.SendAsync(item.ReadText!);
            };
        }
    }
}
