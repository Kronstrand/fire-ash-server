using fire_ash_server.Abstract_Entities;
using fire_ash_server.Dialogue;
using fire_ash_server.Enums;
using fire_ash_server.Props;
using fire_ash_server.Props.Items;

namespace fire_ash_server.World
{
    internal static class EldronDialogue
    {
        public static DialogueNode Greeting()
        {
            DialogueNode n1 = new DialogueNode(
                 "The harvest has not failed. It has only changed its way of coming."
             );

            DialogueNode n2_faith = new DialogueNode(
                "Yes... yes. Lorath will guide us."
            );

            DialogueNode n2_discomfort = new DialogueNode(
                "It is not reassuring because I cannot tell what the harvest is becoming. But do not take that worry to the town."
            );

            DialogueNode n2_blessing = new DialogueNode(
                "Of course, my child."
            );
            n2_blessing.OnAfterEvent = (dm) =>
            {
                Effect effect = new Effect();
                effect.LightRadiusModifer = Light.Dim;
                effect.rollModifiers.Add(new RollModifier(RollType.Attack, 1));
                BuffDebuff buff = new BuffDebuff("Blessed by Lorath", 1200, effect);
                if (dm.SpeakingCharacter.SpeakingTo != null)
                {
                    dm.SpeakingCharacter.SpeakingTo.AddBuffDebuff(buff);
                    dm.SpeakingCharacter.CurrentRoom.BroadcastToSoulsInRoom(
                        $"{dm.SpeakingCharacter.Name} places his hands gently upon {dm.SpeakingCharacter.SpeakingTo.Name}'s shoulders and murmurs: \"Bless this one, in whom we place our trust, to carry out your divine will in your holy name.\"" +
                        $"\n* {dm.SpeakingCharacter.SpeakingTo.Name} feels a quiet blessing of Lorath settle upon them. *");
                }
            };

            DialogueNode n2_beg = new DialogueNode("I am sorry, my child. The temple has little to spare.");

            n2_beg.OnBeforeEvent = (dm) => {
                if (dm.SpeakingCharacter.SpeakingTo == null)
                    return;
                double totalGold = dm.SpeakingCharacter.GetTotalCoinValue();
                if (totalGold > 10)
                {
                    dm.SpeakingCharacter.TransferCoinTo(dm.SpeakingCharacter.SpeakingTo, 10, 0);
                    dm.CurrentNode = new DialogueNode("Of course, my child. Take 10 gold pieces, and may Lorath see you through.");
                }
            };


            DialogueNode n2_give = new DialogueNode(
                "That is generous, my child. Lorath will surely put it to good use."
            );

            n2_give.OnBeforeEvent = (dm) =>
            {
                if (dm.SpeakingCharacter.SpeakingTo == null)
                    return;

                double totalGold = dm.SpeakingCharacter.SpeakingTo.GetTotalCoinValue();

                if (totalGold >= 20)
                {
                    dm.SpeakingCharacter.SpeakingTo.TransferCoinTo(
                        dm.SpeakingCharacter,
                        20,
                        0
                    );

                    dm.SpeakingCharacter.SpeakingTo.ModifyRelationshipTo(dm.SpeakingCharacter, -1);
                    dm.CurrentNode = new DialogueNode(
                        "Thank you, my child. May Lorath remember your generosity."
                    );

                }
            };

            n1.AddChoice("That is not reassuring.", n2_discomfort);
            n1.AddChoice("Lorath will see it through.", n2_faith);
            n1.AddChoice("Father, would you grant me a blessing in these trying times?", n2_blessing);
            //n1.AddChoice("Could you spare a coin for a poor soul?", n2_beg);

            DialogueNode missingBook = new DialogueNode(
                "The book has gone missing!"
            );


            DialogueNode initNode = new DialogueNode("");
            initNode.OnBeforeEvent = (dm) =>
            {

                Item? alter = dm.SpeakingCharacter.CurrentRoom.GetItemById(Ids.templeOfLorath_altar);
                if (alter != null)
                {
                    bool hasBook = alter.Items.Any(i => i.Name == Names.TheTeachingsofLorath);

                    if (hasBook)
                    {
                        dm.CurrentNode = n1;

                        Character caretaker = dm.SpeakingCharacter;
                        if (dm.SpeakingCharacter.SpeakingTo == null)
                            return;
                        Character speakingPlayer = dm.SpeakingCharacter.SpeakingTo;
                        double speakingPlayerCoins = speakingPlayer.GetTotalCoinValue();

                        if (speakingPlayerCoins >= 20)
                            dm.CurrentNode.AddChoice("I would like to give 20 gold to the temple.", n2_give);

                        if (speakingPlayerCoins < 10)
                            dm.CurrentNode.AddChoice("Could you spare a coin for a poor soul?", n2_beg);
                        else
                        {
                            dm.CurrentNode.AddChoice("Could you spare a coin for a poor soul? (Deception)", n2_beg);
                            n2_beg.OnBeforeEvent = (dm) =>
                            {
                                Roll deceptionRoll = new Roll(speakingPlayer.GetModifer(Skill.Deception), RollType.SkillCheck, speakingPlayer);

                                if (deceptionRoll.GetSum() >= caretaker.GetPassiveDC(Skill.Insight))
                                {
                                    _ = speakingPlayer.Soul.SendAsync($"You rolled {deceptionRoll} on your deception check and succeeded.");

                                    if (caretaker.GetTotalCoinValue() > 10)
                                    {
                                        caretaker.TransferCoinTo(speakingPlayer, 10, 0);
                                        dm.CurrentNode = new DialogueNode(
                                            (dm) => { return $"{caretaker.Name} eyes you suspiciously and says: \"Of course, my child. Please take 10 gold pieces.\""; });
                                    }
                                }
                                else
                                {
                                    _ = speakingPlayer.Soul.SendAsync($"You rolled {deceptionRoll} on your deception check and failed.");
                                    speakingPlayer.ModifyRelationshipTo(caretaker, -1);
                                    dm.CurrentNode = new DialogueNode("Please don't mock Lorath... I'm sure you have coins in your pocket.");

                                }
                            };
                        }

                            return;
                    }
                }

                dm.CurrentNode = missingBook;
            };

            return initNode;
        }
    }
}
