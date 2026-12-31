using fire_ash_server.Dialogue;
using fire_ash_server.Enums;

namespace fire_ash_server.World
{
    internal static class FenDialogue
    {
        public static DialogueNode Greeting()
        {
            var greeting = new DialogueNode(_ =>
                "Fen rests her elbows on the railing and looks out over the rooftops.\n" +
                "\"See that chimney with a bit missing? I spent half my childhood up there.\"");
            greeting.AddChoice("What were you doing up there?", new DialogueNode(_ =>
                "\"Keeping watch. If I saw the owner coming home, I'd drop a pebble down the chimney. " +
                "That meant my brother had to make do with whatever silver he'd found so far.\"\n" +
                "Fen rubs a thumb over a smooth patch on the railing.\n" +
                "\"Funny. I only ever mean to stop here for a minute.\""));
            greeting.AddChoice(new DialogueChoice("Are you selling anything?", _ => new DialogueNode(_ =>
                "Fen taps the brass badge on her apron.\n" +
                "\"Get someone at the Penny Court to put in a good word for you and I'll show you what I've got.\""),
                dm => dm.SpeakingCharacter.GetRelationshipStatus(dm.Initiater!) == RelationshipStatus.neutral));
            return greeting;
        }
    }
}
