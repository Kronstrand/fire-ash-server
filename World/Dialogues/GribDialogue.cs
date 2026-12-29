using fire_ash_server.Dialogue;
using fire_ash_server.Props.Items.Weapons;

namespace fire_ash_server.World
{
    internal static class GribDialogue
    {
        public static DialogueNode Greeting()
        {
            DialogueNode greeting = new DialogueNode("Name's Grib. Kettle Runner.");
            greeting.AddChoice("What does a Kettle Runner do?", new DialogueNode(
                "I fetch things for the kettles. Mostly berries."));

            DialogueNode hurry = new DialogueNode("Can't stop. Thrum's waiting. Nice talking to you.");
            DialogueNode basket = new DialogueNode(
                "Nothing. And if anyone in Goldfield asks, I found it on the ground.");
            DialogueNode warning = new DialogueNode(dm =>
                dm.SpeakingCharacter.GetMainHand() is Sword or Dagger || dm.SpeakingCharacter.GetOffHand() is Sword or Dagger
                ? $"{dm.SpeakingCharacter.Name} tightens his grip on his blade. \"Goldberries. There. Ask me one more question and I'll stick you.\""
                : $"{dm.SpeakingCharacter.Name} balls his hands into fists. \"Goldberries. There. Ask me one more question and I'll hit you.\"");
            DialogueNode attack = new DialogueNode("I warned you!");
            attack.OnAfterEvent = dm => dm.Initiater!.SetEnableCombatWith(dm.SpeakingCharacter);

            DialogueNode farewell = new DialogueNode("Right. Good. Off I go.");
            hurry.AddChoice("What's in the basket?", basket);
            hurry.AddChoice("I'll let you get on with it.", farewell);
            basket.AddChoice("You found nothing on the ground?", warning);
            basket.AddChoice("Didn't see a thing.", farewell);
            warning.AddChoice("Who are the berries for?", attack);
            warning.AddChoice("All right. No more questions.", farewell);

            greeting.OnBeforeEvent = dm =>
            {
                if (dm.SpeakingCharacter.Inventory.Items.Any(item => item.Name == Names.Goldberry))
                    dm.CurrentNode = hurry;
            };
            return greeting;
        }
    }
}
