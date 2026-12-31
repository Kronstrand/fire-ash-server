using System;
using fire_ash_server.Enums;
using fire_ash_server.Props;
using fire_ash_server.Props.Items;
using static fire_ash_server.Helpers;

namespace fire_ash_server.Moves
{
    internal class BuyItem : Move
    {
        public BuyItem(Soul soul, Item item, Character vendor) : base(MoveKey.bi.ToString(), "", item)
        {
            AllowedInTrade = true;
            PropPosition = item.GetPropPosition();
            Character player = soul.Character;
            var price = item.GetTradePrice(vendor, player, buying: true);
            Description = $"Buy {item.Name} ({PriceToString(price)}).";

            Action = () =>
            {
                if (player.TradingWith != vendor || !vendor.CanTradeWith(player) || item.HeldByCharacter() != vendor)
                    return soul.SendAsync("That trade is no longer available.");

                if (!player.TryBuyItem(vendor, item, price))
                    return soul.SendAsync($"You can't afford {item.Name}.");

                return soul.SendAsync($"You buy {item.Name} from {vendor.Name} for {price.Gold} gold and {price.Silver} silver.");
            };
        }
    }
}
