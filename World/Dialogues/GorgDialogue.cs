using fire_ash_server.Dialogue;
using fire_ash_server.Enums;

namespace fire_ash_server.World
{
    internal static class GorgDialogue
    {
        public static DialogueNode Greeting()
        {
            // The stressed-out opener
            DialogueNode n1 = new DialogueNode((dm) =>
            {
                return $"{dm.SpeakingCharacter.Name} slams his fist down onto a stack of wet parchment, causing his bone necklaces to clatter violently. " +
                       $"\"Do you mind?! I am trying to calculate the decay-velocity of the lower wetlands and Thrum hasn't sent up his afternoon log! " +
                       $"The Doctrine of the Great Rot expects a five percent increase in stagnation this quarter, and I am working with amateurs!\"";
            });

            // Node: Inquiring about the Doctrine / Management
            DialogueNode n2_doctrine = new DialogueNode((dm) =>
            {
                return $"\"What is it? It's administrative efficiency!\" {dm.SpeakingCharacter.Name} waves his quill wildly, leaving a trail of black dots in the air. " +
                       $"\"Solthera is dead. The old ecosystem is unsupported legacy code! We are transitioning the valley to an automated, mold-forward infrastructure. " +
                       $"But do the higher-ups supply more paddles? No! Do they fix the vat alignment? No! Just 'Gorg, optimize the rot!'\"";
            });

            // Node: Complaining about Thrum
            DialogueNode n2_thrum = new DialogueNode((dm) =>
            {
                return $"\"Thrum? Don't get me started on Thrum!\" {dm.SpeakingCharacter.Name} pulls at his hair, making his ornaments shake. " +
                       $"\"The man has zero vertical mobility drive. I tell him to stir clockwise for optimal spore distribution, and he just stares at me. " +
                       $"He's been 'quiet quitting' since the first age! If he weren't the only one who could survive the vat fumes, I'd outsource him to the goblins.\"";
            });

            // Node: Player threatens him
            DialogueNode n2_threat = new DialogueNode((dm) =>
            {
                return $"{dm.SpeakingCharacter.Name} freezes, looking at your weapon, then lets out a manic, high-pitched laugh. " +
                       $"\"Oh, brilliant. Go ahead! Kill the middleman! Let's see how the audit goes when the High Cultists arrive and find no one " +
                       $"has logged the carcass-to-muck ratios! Do you know how much paperwork an assassination causes? The supply chain will freeze!\"";
            });

            // Linking options to Node 1
            n1.AddChoice("What exactly is the 'Doctrine of the Great Rot'?", n2_doctrine);
            n1.AddChoice("Why don't you go down there and make Thrum do his job?", n2_thrum);
            n1.AddChoice("I'm here to put an end to your pollution, Shaman.", n2_threat);

            // Deep dive into the Bureaucracy
            DialogueNode n3_audit = new DialogueNode((dm) =>
            {
                return $"{dm.SpeakingCharacter.Name} scoffs, muttering under his breath as he scribbles a note. " +
                       $"\"The world ended, {OrcInsult(dm)}. Everyone is just trying to keep the lights on. The humans in Goldfield pretend they're still noble knights; " +
                       $"we catalog fungus. At least our metrics are honest. Now, if you're not going to hand me a ledger, get out of my office. The wind is ruining my margins.\"";
            });
            n2_doctrine.AddChoice("You're treating a holy apocalypse like a corporate audit.", n3_audit);

            DialogueNode n3_thrum_content = new DialogueNode((dm) =>
            {
                return $"\"Content?!\" {dm.SpeakingCharacter.Name} gasps, his quill snapping cleanly in his ink-stained fist. " +
                       $"\"That is exactly the problem! He has zero growth mindset! The whole valley is collapsing under systemic rot, " +
                       $"and his professional development goals are 'stir and sleep'?! If everyone had his complete lack of corporate synergy, " +
                       $"the Great Decay wouldn't even make it past the outer marshes by winter!\"";
            });
            n2_thrum.AddChoice("Honestly, I talked to him. He seems content just stirring.", n3_thrum_content);

            return n1;
        }

        private static string OrcInsult(DialogueManager dm)
        {
            if (dm.SpeakingCharacter.SpeakingTo != null)
            {
                if (dm.SpeakingCharacter.SpeakingTo.Kindred == Kindred.Human)
                    return "smooth-skin";
                else if (dm.SpeakingCharacter.SpeakingTo.Faction != dm.SpeakingCharacter.Faction)
                    return "outsider";
            }
            return "princess";
        }
    }
}
