using fire_ash_server.Enums;
using fire_ash_server.Moves;
using fire_ash_server.Props;
using fire_ash_server.Props.Items;
using fire_ash_server.Props.Items.Weapons;

namespace fire_ash_server.World.Goldfield.Cave
{
    internal static class BellLoft
    {
        public static Room Create(bool initProps)
        {
            Room loft = new Room(RoomKey.BellLoft, "The Bell Loft",
                "A wooden loft crowns a round stone tower. A great bronze bell hangs from a beam above the stairwell, " +
                "its rope dropping straight down the centre. A length of driftwood is wedged between two rafters above the bell.");

            Item bell = new Item("Widows' Bell", "Above the stairwell",
                $"Nine names are cut into the bronze rim. {ThievesDen.MemorialNames}. The last name has been traced so often the letters shine.",
                "bellLoft.bell");
            loft.AddItem(bell);

            Item rope = new Item("Bell Rope", "Below the bell",
                "The thick hemp rope brushes the edge of the landing. Far below, its frayed end touches the stone floor of the waterworks.",
                "bellLoft.rope");
            rope.AddMove(new SkillCheck(MoveKey.slide.ToString(), "Slide down the bell rope to the Old Waterworks.",
                new SkillNumber(Skill.Athletics, 5), false,
                soul => SlideDown(soul, true), soul => SlideDown(soul, false))
            {
                BeforeRollMessage = "slides down the bell rope.",
                Range = RangeType.CloseSingleTarget,
                IsMovement = true,
                AllowedInCombat = false,
                Repeatable = true
            });
            loft.AddItem(rope);

            if (initProps)
            {
                Character orren = new Character("Orren",
                    "A broad man with a bell ringer's shoulders wears a black band round his left sleeve. " +
                    "The last two fingers of his right hand are missing.",
                    Kindred.Human, CreatureType.Humanoid, 15, 9, 13, 10, 14, 10,
                    "Orren lies with his good hand pressed to his ear.")
                { UniqueName = true, Gender = Gender.Male, Title = "Bell Ringer", HP = 18 };
                orren.SetFaction(FactionKey.PennyCourt);
                orren.SetDialogue(DialogueKey.Orren);
                orren.AddFeat(FeatKey.MeleeAttack);
                orren.AddEquippedItem(InventorySlot.MainHand, WeaponList.RustedSword());
                orren.AddToInventory(NellsKnife());
                orren.GoToRoom(loft);
                orren.SetPost(bell);
            }

            return loft;
        }

        private static Task<string> SlideDown(Soul soul, bool success)
        {
            Character player = soul.Character;
            Room waterworks = Program.WorldSoul.GetRoom(RoomKey.NinthSluice);
            Room stairs = Program.WorldSoul.GetRoom(RoomKey.WindingStaircase);
            player.GoToRoom(waterworks, broadcast: true, via: stairs, onArrival: () =>
            {
                if (success)
                {
                    waterworks.BroadcastToSoulsInRoom($"{player.Name} lands lightly at the foot of the stairs.");
                    return;
                }

                player.BroadcastToSoulsInRoom($"{player.Name} loses grip on the rope and falls the last few feet onto the stone floor.");
                player.TakeDamage(new Damage(new Roll(new Die(1, 4), 0, RollType.Damage, null), DamageType.Bludgeoning), "the fall");
            });
            return Task.FromResult("");
        }

        internal static Dagger NellsKnife() => new Dagger(Names.NellsKnife,
            "A sailor's knife with a white bone handle. Nine little bells are stamped into the blade.")
        {
            CreatureTypeModifiers = { new CreatureTypeModifier(CreatureType.Undead, 1) }
        };

        public static void AddExits(Room loft, Room den, Room stairs)
        {
            loft.AddExit(new Exit(
                "At the open side of the loft",
                "Wooden stairs lead down to a cluster of houses. A hundred oil lamps light a long supper table between them.",
                den, $"{loft.RoomKey}To{den.RoomKey}"));

            loft.AddExit(new Exit(
                "Below the bell",
                "A stone staircase winds down the inside of the tower. Far below, water roars against stone.",
                stairs, $"{loft.RoomKey}To{stairs.RoomKey}"));
        }
    }
}
