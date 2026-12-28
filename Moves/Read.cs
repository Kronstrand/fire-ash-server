using fire_ash_server.Enums;
using fire_ash_server.Props.Items;

namespace fire_ash_server.Moves
{
    internal class Read : Move
    {
        public Read(Soul soul, Item item) : base(MoveKey.rd.ToString(), $"Read {item.Name}.", item)
        {
            Action = () =>
            {
                if (!soul.Character.Inventory.Items.Contains(item) || item.ReadText == null)
                    return soul.SendAsync("You need to have that in your inventory to read it.");

                return soul.SendAsync(item.ReadText);
            };
        }
    }
}
