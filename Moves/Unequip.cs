using fire_ash_server.Enums;
using fire_ash_server.Props.Items;

namespace fire_ash_server.Moves
{
    internal class Unequip : Move
    {
        public Unequip(Soul soul, Item item, InventorySlot slot)
            : base(MoveKey.uq.ToString(), $"Unequip {item.Name}.", item)
        {
            Action = async () =>
            {
                var character = soul.Character;
                var room = character.CurrentRoom;
                bool roomWasLit = room.GetLightState(character) > Light.Darkness;

                if (!character.EquippedItems.TryGetValue(slot, out var equipped) ||
                    equipped != item || !character.TryUnequipFromSlot(slot))
                {
                    await soul.SendAsync($"{item.Name} is no longer equipped.");
                    return;
                }

                character.LookBackFromItem(item);
                character.BroadcastToSoulsInRoom($"{character.Name} unequips {item.Name}.");
                if (roomWasLit && room.GetLightState(character) == Light.Darkness)
                    await LookAt.LookAtAction(soul, room);
            };
        }
    }
}
