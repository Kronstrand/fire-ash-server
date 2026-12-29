using fire_ash_server.Dialogue;
using fire_ash_server.Props;
using fire_ash_server.Props.Items;

namespace fire_ash_server.World
{
    internal static class ThrumDialogue
    {
        public static DialogueNode Greeting()
        {
            // The deadpan opener
            DialogueNode n1 = new DialogueNode((dm) =>
            {
                return $"{dm.SpeakingCharacter.Name} doesn't look up from the cauldron. He just leans heavily on his paddle and sighs. " +
                       $"\"If you're going to kill me, do it clean. I don't want to bleed on the apron. The grease is impossible to get out.\"";
            });

            // Node: Inquiring about the vats / The downstream pollution
            DialogueNode n2_vats = new DialogueNode((dm) =>
            {
                return $"\"Boiling the blight-mash.\" {dm.SpeakingCharacter.Name} gives the sludge a lazy, wet stir. " +
                       $"\"The shamans like to preach about the Doctrine of the Great Rot up on the hill, but I'm the one who has to stir " +
                       $"the garbage down here so it flows downstream. Don't go into logistics.\"";
            });

            // Node: Epic confrontation / Tearing down the camp
            DialogueNode n2_camp = new DialogueNode((dm) =>
            {
                return $"\"Tear it down?\" {dm.SpeakingCharacter.Name} snorts, wiping sweat from his heavy brow. \"Go ahead. The walls are just woven brambles " +
                       $"and rot anyway. Might save me the trouble of sweeping. Just don't knock the vat over, or the shaman will make " +
                       $"me re-boil the whole batch.\"";
            });

            // Node: Direct hostility / Intimidation
            DialogueNode n2_threat = new DialogueNode((dm) =>
            {
                return $"{dm.SpeakingCharacter.Name} slowly blinks his tired eyes at you. \"Buddy, my lower back is gone and I've been smelling boiled " +
                       $"carcasses since sunrise. You think a sword scares me? Go ahead. It's an early clock-out.\"";
            });

            // Hooking the choices to the first node
            n1.AddChoice("What exactly is stewing in these cauldrons?", n2_vats);
            n1.AddChoice(new DialogueChoice("Could you dip one of my goldberries in the kettle?", dm =>
            {
                Character player = dm.Initiater!;
                Character thrum = dm.SpeakingCharacter;
                Item? berry = player.Inventory.Items.FirstOrDefault(i => i.Name == Names.Goldberry);
                if (berry == null || thrum.CurrentRoom.GetItemById(Ids.ClayVats) is not Item vats ||
                    thrum.IsInGroupWith(vats) != true)
                    return new DialogueNode("I need a berry and a kettle. Count 'em.");

                player.LookBackFromItem(berry);
                player.DestroyHeldItem(berry);
                player.AddToInventory(new Item(Names.PoisonedGoldberry,
                    "Black mash clings to the wrinkles of a goldberry. It smells sickly sweet.", 0.3));
                return new DialogueNode(d => $"{d.SpeakingCharacter.Name} dips the berry in the bubbling mash and hands it back. " +
                    "\"Saw a grave rat eat one of those once. Went stiff as a board. " +
                    "Didn't make a sound till Grib dropped it.\"");
            }, dm => dm.SpeakingCharacter.CurrentRoom.GetItemById(Ids.ClayVats) is Item vats &&
                     dm.SpeakingCharacter.IsInGroupWith(vats) == true &&
                     dm.Initiater!.Inventory.Items.Any(i => i.Name == Names.Goldberry)));
            n1.AddChoice("Is Grib really going to get a turn with the paddle?", new DialogueNode(
                "Told him he could hold it when I was done stirring. Six months ago, that was."));
            n1.AddChoice("I am here to tear this camp to the ground.", n2_camp);
            n1.AddChoice("Stand aside, orc. Your end has come.", n2_threat);

            DialogueNode n3_purpose = new DialogueNode((dm) =>
            {
                return $"\"The grand plan? Ask the boys with the bone necklaces up top,\" {dm.SpeakingCharacter.Name} grunts, leaning his weight back onto the paddle. " +
                       $"\"Something about breaking the valley's spirit from the roots up. Personally, I think they just like the smell. " +
                       $"I don't get paid to think. I get paid in moldy hardtack to keep the fire hot.\"";
            });

            DialogueNode n3_quit = new DialogueNode((dm) =>
            {
                return $"{dm.SpeakingCharacter.Name} looks at you for a long, flat beat, then looks back at the vat. " +
                       $"\"And go where? The other camps are exactly like this one, just with pointier spikes and worse hours. " +
                       $"At least down here by the creek, nobody expects me to march. I stir, I sleep, I repeat. There are worse gigs.\"";
            });

            n2_vats.AddChoice("Why poison the downstream water supply on purpose?", n3_purpose);
            n2_vats.AddChoice("You know you don't have to stay here and do this, right?", n3_quit);

            return n1;
        }
    }
}
