using fire_ash_server.Dialogue;
using fire_ash_server.Props;
using fire_ash_server.Props.Items;

namespace fire_ash_server.World
{
    internal static class BrakkaDialogue
    {
        public static DialogueNode Greeting()
        {
            DialogueNode greeting = new DialogueNode(dm =>
                $"{dm.SpeakingCharacter.Name} cups a hand behind one ear. \"What? Face me when you talk. I can read lips. Mostly.\"");

            DialogueNode meal = new DialogueNode(
                "Fine meal goes in the kettles. Binds the fat to the muck. Otherwise the fat floats off and the muck " +
                "sinks and all we've done is wash a pig.");
            meal.AddChoice("What happens to the coarse stuff?", new DialogueNode(
                "Gorg used to send it through twice. Now we call it grit and put it on the plank walk. " +
                "First winter I've kept all my teeth."));
            greeting.AddChoice("What do the Keepers use bone meal for?", meal);

            DialogueNode jam = new DialogueNode(dm =>
                $"{dm.SpeakingCharacter.Name} presses two fingers to the floorboards. \"Sometimes the teeth catch. " +
                "Wheel pulls hard enough, they come loose. It's the three little taps in between I don't like.\"");
            jam.AddChoice("Have you looked inside?", new DialogueNode(
                "Aye. Empty. So I tapped three times on the casing and put my cheek up against it. " +
                "That's how I lost the hearing on this side."));
            greeting.AddChoice("Does the mill ever stop?", jam);

            DialogueNode MillingChoice(bool all)
            {
                DialogueNode choice = new DialogueNode("");
                choice.OnBeforeEvent = dm =>
                {
                    if (dm.Initiater is not Character player)
                        return;

                    var skulls = player.Inventory.Items.Where(item => item.Name == Names.WolfSkull);
                    var batch = (all ? skulls : skulls.Take(1)).ToList();
                    if (batch.Count == 0)
                    {
                        dm.CurrentNode = new DialogueNode("Can't grind thin air. Bring me a wolf skull and I'll make you some dust.");
                        return;
                    }

                    foreach (Item skull in batch)
                    {
                        player.LookBackFromItem(skull);
                        player.DestroyHeldItem(skull);
                        player.AddToInventory(ConsumableList.BoneDust());
                    }

                    dm.CurrentNode = new DialogueNode(batch.Count == 1
                        ? "There. One wolf skull, one pouch of bone dust. Keep it dry."
                        : $"There you go. {Helpers.NumberToWord(batch.Count)} pouches of bone dust. Mind you don't breathe it in.");
                };
                return choice;
            }

            DialogueNode grindOne = MillingChoice(all: false);
            DialogueNode grindAll = MillingChoice(all: true);
            greeting.AddChoice("Can you grind wolf skulls into bone dust for me?", dm =>
            {
                int count = dm.Initiater?.Inventory.Items.Count(item => item.Name == Names.WolfSkull) ?? 0;
                if (count <= 1)
                    return grindOne;

                DialogueNode quantity = new DialogueNode(
                    $"I count {Helpers.NumberToWord(count).ToLowerInvariant()} wolf skulls in your pack. Want me to grind the lot or just one?");
                quantity.AddChoice("Just one, please.", grindOne);
                quantity.AddChoice("Grind them all.", grindAll);
                return quantity;
            });
            return greeting;
        }
    }
}
