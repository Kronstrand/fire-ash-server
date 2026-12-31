using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using fire_ash_server.Abstract_Entities;
using fire_ash_server.Enums;
using fire_ash_server.Props;
using fire_ash_server.Props.Items;
using static fire_ash_server.Helpers;

namespace fire_ash_server.Moves
{
    internal class MoveTo : Move
    {
        public MoveTo(Soul soul, Prop targetProp) : base(MoveKey.m.ToString(), CreateMoveName(soul.Character, targetProp), targetProp)
        {
            Range = RangeType.RangeSingleTarget;
            IsMovement = true;
            MoveDuration = 2000;

            Action = async () =>
            {
                bool interruptMove = false;
                Grouping? grouping = soul.Character.GetGrouping();
                if (grouping != null)
                    interruptMove = await grouping.RunAllOnBeforeMoveFromEventsInGroup(soul);

                if (interruptMove)
                    return;

                if (targetProp.GetLightState(null) != Light.Darkness)
                    soul.Character.BroadcastToSoulsInRoom($"{soul.Character.Name} moves to {CreatePropName(targetProp)}.");
                else
                {
                    string context = targetProp.ContextDescription is { Length: > 0 } description
                        ? $", {ToLowerFirstChar(RemoveLastDot(description))}"
                        : "";
                    soul.Character.BroadcastToSoulsInRoom($"{soul.Character.Name} moves into the darkness{context}.");
                }

                if (targetProp is ItemPile pile)
                {
                    var contents = pile.Contents(soul.Character);
                    if (contents.Count == 0)
                    {
                        await soul.SendAsync("The pile is gone.");
                        return;
                    }
                    soul.Character.MoveToGroup(contents[0]);
                    if (pile.Group == null)
                    {
                        foreach (var item in contents.Skip(1))
                            item.MoveToGroup(contents[0]);
                        pile.Group = contents[0].GetGrouping();
                    }
                }
                else
                    soul.Character.MoveToGroup(targetProp);
                if (soul.Character.LookAt != targetProp)
                {
                    soul.Character.SetLookAt(targetProp);
                    await LookAt.LookAtAction(soul, targetProp);
                }

                if (!soul.Character.IsHidden())
                    TriggerHostileCloseCombat(soul, targetProp);

                grouping = soul.Character.GetGrouping();
                if (grouping != null)
                    foreach(Prop prop in grouping.Props)
                        await prop.RunOnAfterMoveToEvents(soul);
            };
        }
        public static string CreateMoveName(Character character, Prop prop)
        {
            if (prop.DynamicDescription && prop.GetLightState(character) == Light.Darkness)
            {
                if (prop.ContextDescription == null) throw new Exception($"{prop.Name} has no context description");

                return $"Move into the darkness, {ToLowerFirstChar(prop.ContextDescription)}.";
            }
            else
                return $"Move to {CreatePropName(prop)}.";
        }

        public static string CreatePropName(Prop prop)
        {
            if (prop is Exit)
                return ((Exit)prop).GoToRoom.Name + " Entrance";

            return prop.Name;
        }


    }
}
