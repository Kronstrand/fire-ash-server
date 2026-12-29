using fire_ash_server.Dialogue;
using fire_ash_server.Enums;
using fire_ash_server.Props;
using fire_ash_server.Props.Items;

namespace fire_ash_server.World
{
    internal static class MiraDialogue
    {
        public static DialogueNode Greeting()
        {
            DialogueNode greeting = new DialogueNode(
                "If you're heading out to the fields, I'll buy any goldberries you bring back. " +
                "Takes three for a pie. Four if I let Felendrik near the kitchen.");
            greeting.AddChoice("Where do they grow?", new DialogueNode(
                "Take the dirt path from Goldfield Square to the farmland. Look for a twisted bush " +
                "near the edge of the fields. Pick the wrinkled ones. They're the sweetest."));
            greeting.AddChoice("What if I find fewer than three?", new DialogueNode(
                "I'll buy them one at a time. Sell me what you've got and I'll put them aside till I have enough."));
            greeting.OnAfterEvent = dm =>
            {
                Character player = dm.Initiater!;
                Character mira = dm.SpeakingCharacter;
                if (mira.GetPersonalRelationship(player) < 1 || player.HasFlag(FlagKey.LearnedAboutGraveRatPie, mira.Id))
                    return;

                mira.BroadcastToSoulsInRoom($"{mira.Name} glances towards the door and leans in.");
                _ = player.Soul.SendAsync(
                    "Mira whispers, \"There's another pie I make. Reckon I can trust you to keep quiet about it. " +
                    "Gran always said grave rats spend so much time among the dead, they learn to keep the voices out. " +
                    "Tie a knot in the crust and for an hour after you eat it, you can too. " +
                    "Old witchcraft. They ran Gran out of two villages for it.\n\n" +
                    "Bring me one portion of grave rat meat and I'll bake you one. " +
                    "And if anyone asks, you had the goldberry.\"");
                player.AddFlag(new Flag(FlagKey.LearnedAboutGraveRatPie, mira.Id));
            };
            greeting.AddChoice(new DialogueChoice("Quietly ask for a grave rat pie.", dm =>
            {
                Character player = dm.Initiater!;
                Item? meat = player.Inventory.Items.FirstOrDefault(i => i.Name == Names.GraveRatMeat);
                if (meat == null)
                    return new DialogueNode("")
                    {
                        OnAfterEvent = d => _ = d.Initiater!.Soul.SendAsync(
                            "Mira whispers, \"I'll need one portion of grave rat meat. Keep it wrapped, mind.\"")
                    };

                player.LookBackFromItem(meat);
                player.DestroyHeldItem(meat);
                player.AddToInventory(ConsumableList.GraveRatPie());
                return new DialogueNode(d => $"{d.SpeakingCharacter.Name} disappears into the kitchen. " +
                    $"A little while later she slips {player.Name} a warm parcel wrapped in brown paper.");
            }, dm => dm.SpeakingCharacter.GetPersonalRelationship(dm.Initiater!) >= 1 &&
                     dm.Initiater!.HasFlag(FlagKey.LearnedAboutGraveRatPie, dm.SpeakingCharacter.Id)));
            greeting.AddChoice("I'll keep an eye out.", new DialogueNode(
                "Much obliged. And if you see a goblin with a basket, pick faster."));
            return greeting;
        }
    }
}
