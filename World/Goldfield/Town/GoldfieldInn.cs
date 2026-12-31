using fire_ash_server.Enums;
using fire_ash_server.Props;
using fire_ash_server.Props.Items;
using fire_ash_server.Props.Items.Armoring;
using static fire_ash_server.Helpers;

namespace fire_ash_server.World.Goldfield.Town
{
    internal class GoldfieldInn
    {
        public static Room Create(bool initProps, Room goldfieldSquare)
        {
            Room goldfieldInn = new Room(
                RoomKey.GoldfieldInn,
                "The Golden Hearth Inn",
                "The hearth flickers weakly, smoke curling into a blackened ceiling. " +
                "The furniture is scarred and worn, the rug threadbare and damp in places. " +
                "Mugs line the shelves, some chipped, some cracked, and the lingering scent of old ale and burnt wood fills the room."
            );

            Item innCounter = new Item(
                "Scorched Counter",
                "At the back of the common room",
                "A long, scarred wooden counter stretches across the room. Plates and mugs sit unevenly, some chipped or broken, " +
                "while sagging shelves behind hold dusty cups and folded linens, darkened with stains.",
                Ids.InnCounter
            );
            goldfieldInn.AddItem(innCounter);

            Room upperFloor = GoldfieldInnUpperFloor.Create(goldfieldInn);

            Exit staircaseUp = new Exit(
                "At the back of the common room",
                "A narrow wooden staircase climbs to the guest room above, its rail darkened by hearth smoke and worn smooth by passing hands.",
                upperFloor,
                "GoldfieldInnStaircaseUp"
            );
            goldfieldInn.AddExit(staircaseUp);

            Exit toSquare = new Exit(
                "The inn's front door creaks as it opens onto Goldfield Square",
                "Beyond the doorway lies the cobblestone square and the town statue.",
                goldfieldSquare,
                "GoldfieldInnToSquare"
            );
            goldfieldInn.AddExit(toSquare);

            if (!initProps)
                return goldfieldInn;

            Character innkeeperMira = new Character(
                Names.Mira,
                $"{Names.Mira}, the innkeeper, moves with careful, wary motions. Her hands are calloused and scarred, and her eyes dart constantly, " +
                "as if expecting trouble at any moment. She wipes the counter with methodical precision, never fully at ease.",
                Kindred.Human,
                CreatureType.Humanoid,
                8, 10, 10, 10, 12, 13,
                $"{Names.Mira} lies sprawled across the floor, her eyes wide in a grim mockery of rest."
            );
            innkeeperMira.IsTrader = true;
            innkeeperMira.TradeModifier = 0.2;
            innkeeperMira.UniqueName = true;
            innkeeperMira.Title = "Innkeeper";
            innkeeperMira.SetDialogue(DialogueKey.Innkeeper);
            innkeeperMira.AddOnAfterSellEvent(EventKey.SellGoldberryToMira, false);
            innkeeperMira.HP = 10;
            innkeeperMira.AddFeat(FeatKey.MeleeAttack);
            innkeeperMira.Faction = Program.WorldSoul.GetFaction(FactionKey.Goldfield);
            innkeeperMira.GoToRoom(goldfieldInn);
            innkeeperMira.MoveToGroup(innCounter);
            innkeeperMira.BehaviorKey = BehaviorKey.Innkeeper;
            innkeeperMira.NextAmbientAction = DateTime.UtcNow;
            innkeeperMira.AddToInventory(new Coins(21, 2));

            Character bardFelendrik = new Character(
                "Felendrik",
                "Felendrik, the bard, carries himself with a quiet, measured presence. His voice is low and steady when he speaks or sings, " +
                "and his gaze lingers just a moment too long, as if weighing more than what is said. His clothes are worn from travel, " +
                "and there is a sense that he is always observing, always listening.",
                Kindred.Human,
                CreatureType.Humanoid,
                9, 12, 10, 11, 11, 16,
                "Felendrik lies still, his expression distant and unreadable, as though his thoughts had already drifted elsewhere."
            );
            bardFelendrik.IsTrader = true;
            bardFelendrik.TradeModifier = 0.2;
            bardFelendrik.UniqueName = true;
            bardFelendrik.Title = "Bard";
            bardFelendrik.BehaviorKey = BehaviorKey.InnBard;
            bardFelendrik.AddOnAfterMoveToEvent(EventKey.TriggerIntroduction, false);
            bardFelendrik.AddOnAfterCombatEvent(EventKey.FelendrikAfterCombat, false);
            bardFelendrik.AddOnAfterAttackEvent(EventKey.FelendrikAfterAttack, false);
            bardFelendrik.SetDialogue(DialogueKey.InnBard);
            bardFelendrik.HP = 10;
            bardFelendrik.AddFeat(FeatKey.MeleeAttack);
            bardFelendrik.AddFeat(FeatKey.RangedAttack);
            bardFelendrik.AddFeat(FeatKey.ViciousMockery);
            bardFelendrik.AddEquippedItem(InventorySlot.MainHand, WeaponList.ShortSword());
            bardFelendrik.AddEquippedItem(InventorySlot.Body, new Armor(
                "Leather Vest",
                "The brown leather is worn smooth across the ribs. A row of small brass buckles fastens one side.",
                ac: 12, value: 10));
            bardFelendrik.Faction = Program.WorldSoul.GetFaction(FactionKey.Goldfield);
            bardFelendrik.AddToInventory(new Coins(9, 2));
            bardFelendrik.GoToRoom(goldfieldInn);

            bardFelendrik.ModifyPersonalRelationship(innkeeperMira, 3);
            innkeeperMira.ModifyPersonalRelationship(bardFelendrik, 3);

            return goldfieldInn;
        }
    }
}
