using fire_ash_server.Dialogue;
using fire_ash_server.Enums;
using fire_ash_server.Props;
using fire_ash_server.Props.Items.Weapons;

namespace fire_ash_server.World
{
    internal static class GarrickDialogue
    {
        public static DialogueNode Greeting()
        {
            DialogueNode greeting = new DialogueNode(
                "I keep spare blades for anyone willing to defend Goldfield. Need one, or have you got one to spare?");

            greeting.AddChoice("Could I have a sword?", dm =>
            {
                Character player = dm.Initiater!;
                Character guard = dm.SpeakingCharacter;
                if (player.HasFlag(FlagKey.ReceivedGuardSword, guard.Id))
                    return new DialogueNode("You've had your blade. Leave the next one for someone else.");

                Sword? sword = guard.Inventory.Items.OfType<Sword>().FirstOrDefault();
                if (sword == null)
                    return new DialogueNode("I'm down to my own blade. Try me again when someone's brought in a spare.");

                player.AddToInventory(sword);
                player.AddFlag(new Flag(FlagKey.ReceivedGuardSword, guard.Id));
                return new DialogueNode(_ =>
                    $"{guard.Name} hands {player.Name} a {sword.Name}.\n" +
                    "\"If the wolves make it past me, you're next in line. Keep it handy.\"");
            });

            greeting.AddChoice("I'd like to donate a sword to the town guard.", dm =>
            {
                Character player = dm.Initiater!;
                Character guard = dm.SpeakingCharacter;
                var swords = player.Inventory.Items.OfType<Sword>().DistinctBy(s => s.Name).ToList();
                if (swords.Count == 0)
                    return new DialogueNode("Doesn't look like you've got a spare. Keep what you're using.");

                DialogueNode offer = new DialogueNode("Which blade can you spare?");
                foreach (Sword sword in swords)
                {
                    offer.AddChoice($"Donate {sword.Name}.", _ =>
                    {
                        if (!player.Inventory.Items.Contains(sword))
                            return new DialogueNode("I don't see that one in your pack.");

                        guard.AddToInventory(sword);
                        player.LookBackFromItem(sword);

                        int donations = player.IncrementFlagCount(FlagKey.DonatedGuardSwords, guard.Id);
                        int received = player.HasFlag(FlagKey.ReceivedGuardSword, guard.Id) ? 1 : 0;
                        int contribution = donations - received;
                        bool earnedReputation = contribution >= 2 && !player.HasFlag(FlagKey.GuardSwordReward, guard.Id);
                        string reply = earnedReputation
                            ? "That's two more blades for the watch. I'll make sure Goldfield knows who to thank."
                            : "Thank you. That's one less soul facing a wolf with a pitchfork.";
                        DialogueNode response = new DialogueNode(_ =>
                            $"{guard.Name} takes the {sword.Name} from {player.Name}.\n\"{reply}\"");
                        if (contribution == 1 && !player.HasFlag(FlagKey.GuardSwordApproval, guard.Id))
                        {
                            response.OnAfterEvent = _ =>
                            {
                                player.AddFlag(new Flag(FlagKey.GuardSwordApproval, guard.Id));
                                guard.ModifyPersonalRelationshipAndBroadcast(player, 1);
                            };
                        }
                        else if (earnedReputation)
                        {
                            response.OnAfterEvent = dialogue =>
                            {
                                player.AddFlag(new Flag(FlagKey.GuardSwordReward, guard.Id));
                                dialogue.ImproveRelationship();
                            };
                        }
                        return response;
                    });
                }
                offer.AddChoice("I've changed my mind.", new DialogueNode("Fair enough. Keep it sharp."));
                return offer;
            });
            greeting.AddChoice("Neither. Just passing through.", new DialogueNode("Watch the road by the fields."));
            return greeting;
        }
    }
}
