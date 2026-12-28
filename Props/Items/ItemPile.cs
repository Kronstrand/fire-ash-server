using fire_ash_server.Abstract_Entities;
using fire_ash_server.Enums;

namespace fire_ash_server.Props.Items
{
    // A temporary look target. The room still owns every item.
    internal sealed class ItemPile : Item
    {
        public const int Minimum = 3;
        public Grouping? Group;

        private ItemPile(Room room, Grouping? group) : base("the pile of items", "On the ground", "")
        {
            HeldBy = room;
            Group = group;
            var landmark = group?.Props.FirstOrDefault(p => (p is Exit || p is Item && !p.IsPickupable()) && !p.IsHidden());
            if (landmark != null)
                Name += $" by {landmark.Name}";
        }

        public static IEnumerable<Item> ForRoom(Room room, Character viewer)
        {
            var visible = room.Items.Where(i => !i.IsHidden()).ToList();
            var piles = visible.Where(i => i.IsPickupable() && i.GetLightState(viewer) != Light.Darkness)
                .GroupBy(i => i.GetGrouping(room)).Where(g => g.Count() >= Minimum)
                .Select(g => g.Key).ToHashSet();
            var shown = new HashSet<Grouping?>();
            foreach (Item item in visible)
            {
                var group = item.GetGrouping(room);
                if (!item.IsPickupable() || !piles.Contains(group))
                    yield return item;
                else if (shown.Add(group))
                    yield return new ItemPile(room, group);
            }
        }

        public List<Item> Contents(Character viewer)
        {
            return viewer.CurrentRoom.Items.Where(i => i.HeldBy == HeldBy && i.IsPickupable() &&
                !i.IsHidden() && i.GetGrouping() == Group && i.GetLightState(viewer) != Light.Darkness).ToList();
        }
    }
}
