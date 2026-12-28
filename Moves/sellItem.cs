using System;
using fire_ash_server.Enums;
using fire_ash_server.Props;
using fire_ash_server.Props.Items;
using static fire_ash_server.Helpers;

namespace fire_ash_server.Moves
{
    internal class SellItem : Move
    {
        public SellItem(Soul soul, Item item, Character vendor) : base(MoveKey.bi.ToString(), "", item)
        {
            AllowedInTrade = true;
            PropPosition = item.GetPropPosition();
            Character player = soul.Character;
            var price = item.GetTradePrice(vendor, player, buying: false);
            Description = $"Sell {item.Name} ({PriceToString(price)}).";

            Action = () =>
            {
                if (player.TradingWith != vendor || item.HeldByCharacter() != player)
                    return soul.SendAsync("That trade is no longer available.");

                if (!vendor.TryBuyItem(player, item, price))
                    return soul.SendAsync($"{vendor.Name} can't afford {item.Name}.");

                player.LookBackFromItem(item);
                return soul.SendAsync($"You sell {item.Name} to {vendor.Name} for {price.Gold} gold and {price.Silver} silver.");
            };
        }
    }
}
