using fire_ash_server.Dialogue;

namespace fire_ash_server.World
{
    internal static class PellDialogue
    {
        public static DialogueNode Greeting()
        {
            DialogueNode greeting = new DialogueNode(
                "Pell. Trader, author, and for three very unpleasant weeks, a footnote in the Goldfield burial register.");
            greeting.AddChoice("What did you write?", new DialogueNode(
                "The Art of Throwing Grave Rats. First proper study of the grave rat as a throwing weapon. " +
                "I did all the drawings myself. Even the view from the receiving end."));
            greeting.AddChoice("How did you get out of the burial register?", new DialogueNode(
                "Had to go down there in person. Twice. First time they said I was upsetting the widow."));
            greeting.AddChoice("I'll have a look at your wares.", new DialogueNode(
                "Take your time. I've got hours. According to the clerk, they're all borrowed."));
            return greeting;
        }
    }
}
