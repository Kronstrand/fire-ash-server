using fire_ash_server.Enums;
using fire_ash_server.Props;
using fire_ash_server.Props.Items;

namespace fire_ash_server.World.Goldfield.Cave
{
    internal static class OverseersOffice
    {
        public static Room Create(bool initProps)
        {
            Room accounts = new Room(RoomKey.SunkenCountingHouse, "Overseer's Office",
                "This cramped office occupies a corner of the waterworks. " +
                "A small window in the stone wall overlooks the sluice gate. A slate hangs beside it. " +
                "Beneath the window, the floorboards sag into black water. An oak desk stands on the last dry boards by the door.");

            Item slate = new Item("Slate", "Beside the window",
                "Under the heading 'Repairs', someone has chalked 'Replace catch on sluice wheel' and underlined it three times.",
                "sunkenCountingHouse.slate");
            accounts.AddItem(slate);

            Item desk = new Item("Overseer's Desk", "On the last dry boards",
                "A heavy oak desk is bolted to the floor. Three brass handles are marked REPAIRS, WAGES and FUNERALS. Each pulls out the same drawer.",
                "sunkenCountingHouse.desk") { HoldsDescription = "inside the" };
            accounts.AddItem(desk);

            //accounts.CreateRespawningMonster(MonsterCreator.DrownedWheelman, 12, 20, 1, desk);

            if (initProps)
            {
                var ledger = new Item(Names.FloodLedger,
                    "A small book in red oilskin. Nine black thumbprints run down the edge of the first page.", 1)
                {
                    Sellable = false,
                    ReadText = "PENNY COURT. FLOOD ACCOUNTS\n\n" +
                        "The outflow tunnel collapsed while the sluice was open. River water flooded the workshops.\n\n" +
                        "Nine workers hauled the gate shut and held the wheel until we could secure it with a chain. " +
                        "Forty people escaped. All nine at the wheel drowned.\n\n" +
                        "Owed to each family, ten gold. Total owing, ninety gold.\n\n" +
                        "The last page is in a child's careful hand.\n\n" +
                        "Father had me count out the money for the families. I made nine little piles of ten. " +
                        "I counted each one twice.\n\n" +
                        "Father tipped all nine piles into one bag and paid the men who had kidnapped my brother Orren.\n\n" +
                        "The kidnappers brought Orren home that evening. He only had eight fingers left.\n\n" +
                        "Father says I am to write that the river took the money.\n\n" +
                        "It didn't.\n\n" +
                        "Vey, nearly thirteen."
                };
                ledger.AddOnAfterPickUpEvent(EventKey.ReturnFloodLedger, false);
                desk.AddItem(ledger);
            }

            return accounts;
        }

        public static void AddExits(Room accounts, Room sluice)
        {
            accounts.AddExit(new Exit(
                "Beside the desk",
                "An open wooden door leads into the main hall of the waterworks.",
                sluice, $"{accounts.RoomKey}To{sluice.RoomKey}"));
        }
    }
}
