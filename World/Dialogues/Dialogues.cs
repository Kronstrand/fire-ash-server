using fire_ash_server.Dialogue;
using fire_ash_server.Enums;

namespace fire_ash_server.World
{
    internal static class Dialogues
    {
        public static Dictionary<DialogueKey, Func<DialogueNode>> Registry = new Dictionary<DialogueKey, Func<DialogueNode>>();

        public static void InitDicts()
        {
            Registry.Add(DialogueKey.CaretakerTempleOfLorath, EldronDialogue.Greeting);
            Registry.Add(DialogueKey.RotMinder, ThrumDialogue.Greeting);
            Registry.Add(DialogueKey.Shaman, GorgDialogue.Greeting);
            Registry.Add(DialogueKey.MarrowMiller, BrakkaDialogue.Greeting);
            Registry.Add(DialogueKey.KettleRunner, GribDialogue.Greeting);
            Registry.Add(DialogueKey.InnBard, FelendrikDialogue.Greeting);
            Registry.Add(DialogueKey.GoldfieldGuard, GarrickDialogue.Greeting);
            Registry.Add(DialogueKey.Innkeeper, MiraDialogue.Greeting);
            Registry.Add(DialogueKey.BridgeTrader, PellDialogue.Greeting);
            Registry.Add(DialogueKey.Vey, VeyDialogue.Greeting);
            Registry.Add(DialogueKey.Orren, OrrenDialogue.Greeting);
            Registry.Add(DialogueKey.Wick, WickDialogue.Greeting);
            Registry.Add(DialogueKey.Fen, FenDialogue.Greeting);
        }
    }
}
