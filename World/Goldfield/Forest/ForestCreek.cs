using fire_ash_server.Enums;
using fire_ash_server.Props;
using fire_ash_server.Props.Items;
using fire_ash_server.World;
using fire_ash_server.World.Goldfield.Forest;

internal class ForestCreekCrossing
{
    public static Room Create(bool initProps, Room forestEdge)
    {
        Room creekCrossing = new Room(
            RoomKey.ForestCreekCrossing,
            "Forest Creek Crossing",
            "A sluggish creek cuts through the trees like a ribbon of black ink. " +
            "A wooden bridge spans the water, its timbers blackened, slick, and rotting in perfect silence. " +
            "It feels less like a crossing and more like a place where someone stopped to think about turning back."
        );

        Item beneathBridge = new Item(
            "Waterlogged Bridge Pilings",
            "Shadowed beneath the rotting timbers",
            "Thick wooden support beams sink deep into the black creek bed. " +
            "Silt, fallen leaves, and tangle-weed collect around the base of the timber, lost in quiet, cold shadow.",
            "creekCrossing.beneathBridge"
        );
        creekCrossing.AddItem(beneathBridge);

        Room overgrownPath = OvergrownForestPath.Create(initProps, creekCrossing);

        Exit toOvergrownPath = new Exit(
            "Across the wooden bridge",
            "The rotting planks of the bridge lead toward an overgrown forest path.",
            overgrownPath,
            "ForestCreekToOvergrownPath"
        );
        creekCrossing.AddExit(toOvergrownPath);

        Exit toForestEdge = new Exit(
            "Where the forest loosens", 
            "The edge of the forest appears.", 
            forestEdge,
            "ForestCreekToForestEdge"
            );

        creekCrossing.AddExit(toForestEdge);

        Room sump = BlackSiltSump.Create(initProps, creekCrossing);

        Exit toSump = new Exit(
            "Downstream",
            "The trees choke out the light where the water slows into a dark sump.",
            sump,
            "ForestCreekToSump"
        );
        creekCrossing.AddExit(toSump);

        Room shallows = Shallows.Create(initProps, creekCrossing);

        Exit toShallows = new Exit(
            "Upstream",
            "A muddy path tracks north along the water. In the distance, the creek visibly widens and flattens into foggy shallows.",
            shallows,
            "ForestCreekToShallows"
        );
        creekCrossing.AddExit(toShallows);

        if (!initProps)
            return creekCrossing;

        Character pell = new Character(
    "Pell",
    "A wiry man in a weathered waxed coat, furnished with more pockets than seems strictly necessary. " +
    "He idly tosses a stiff little rat from hand to hand, occasionally inspecting its balance.",
    Kindred.Human, CreatureType.Humanoid, 10, 14, 12, 13, 8, 14,
    "Pell lies motionless, surrounded by the spilled contents of his many pockets.")
        {
            Title = "Wandering Trader",
            UniqueName = true,
            IsTrader = true,
            TradeModifier = 0.1,
            HP = 15
        };

        pell.SetFaction(FactionKey.Goldfield);
        pell.SetDialogue(DialogueKey.BridgeTrader);
        pell.AddFeat(FeatKey.MeleeAttack);
        pell.AddEquippedItem(InventorySlot.MainHand, WeaponList.StoneKnife());
        pell.AddToInventory(new Coins(13, 40));
        pell.AddToInventory(WeaponList.Torch());
        pell.AddToInventory(ConsumableList.HealthPotion());
        pell.AddToInventory(ConsumableList.BearTrap());
        pell.AddToInventory(WeaponList.TribalShortBow());
        pell.AddToInventory(ConsumableList.ResurrectionStone());

        pell.AddToInventory(new Item(
            "The Art of Throwing Grave Rats",
            "A small, grease-stained handbook bound in coarse leather. " +
            "Its cover depicts a rat in flight, rendered with considerable anatomical enthusiasm. " +
            "The words 'REVISED EDITION' have been added in a different hand.", 1)
        {
            ReadText = "THE ART OF THROWING GRAVE RATS\n" +
                "A Practical Treatise on the Offensive Application of Grave Rats\n" +
                "By Pell, Second Edition\n\n" +

                "Dedicated to my brother Wilf, whose contribution to the first edition " +
                "was greater than either of us anticipated.\n\n" +

                "I. ON THE PREPARATION OF THE BERRY\n\n" +

                "Procure a Wrinkled Goldberry and seek out Thrum at the Rot-Blight Steading. " +
                "When he is attending his simmering clay vats, ask him to dip the berry in his kettle. " +
                "The resulting Poisoned Goldberry is suitable for our purposes. " +
                "It is not suitable for any other purpose known to the author.\n\n" +

                "II. ON THE ACQUISITION OF THE RAT\n\n" +

                "Place the prepared berry upon the ground in the graveyard. " +
                "The rats inhabiting the mausoleum are neither discerning nor particularly suspicious.\n\n" +

                "Once a rat has consumed the berry, allow it to stiffen before collecting it. " +
                "A properly prepared specimen should offer no objection. " +
                "An objection generally indicates that further patience is required.\n\n" +

                "III. ON THE APPLICATION OF THE RAT\n\n" +

                "Fix your attention upon the intended recipient. " +
                "Select the Stiff Grave Rat from your inventory and throw it.\n\n" +

                "Upon impact, the specimen will release a most extraordinary shriek, " +
                "inflicting 1d8 psychic damage upon everyone in the recipient's group. " +
                "A successful DC 12 Wisdom save halves the damage, rounded down.\n\n" +

                "The shriek makes no distinction between friend and foe, " +
                "nor does it appear to respect family ties.\n\n" +

                "IV. ON THE IMPORTANCE OF DISTANCE\n\n" +

                "The author recommends standing well apart from the intended recipient. " +
                "This recommendation was absent from the first edition.\n\n" +

                "ERRATUM\n\n" +

                "The dotted line in the illustration on page six represents the intended " +
                "trajectory of the rat. It does not represent the intended trajectory of Wilf."
        });

        pell.GoToRoom(creekCrossing);
        pell.MoveToGroup(beneathBridge);

        return creekCrossing;
    }
}
