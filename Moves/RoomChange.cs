using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using fire_ash_server.Enums;
using fire_ash_server.Props;

namespace fire_ash_server.Moves
{
    internal class RoomChange : Move
    {
        public RoomChange(Soul soul, Exit exit) : base(MoveKey.r.ToString(), CreateDescription(exit.GoToRoom), exit.GoToRoom)
        {
            IsMovement = true;
            Action = CreateAction(soul, exit);
        }

        private static string CreateDescription(Room room)
        {
            return $"Enter {room.Name}.";
        }

        public static bool CanTraverseInCurrentLight(Character character, Exit exit)
        {
            return character.Soul.IsDaemon ||
                exit.GetLightState(character) != Light.Darkness ||
                (exit.GoToRoom == character.LastRoom &&
                    character.CurrentRoom.GetLightState(character) == Light.Darkness);
        }

        private Func<Task> CreateAction(Soul soul, Exit exit)
        {
            return async () =>
            {
                if (!CanTraverseInCurrentLight(soul.Character, exit))
                {
                    await soul.SendAsync("It's too dark to see the way through.");
                    return;
                }

                if (await exit.RunOnBeforeExitEvents(soul))
                    return;

                await soul.MoveCharToRoomAndSendDescriptionAsync(exit.GoToRoom);

                if (!soul.Character.IsHidden())
                    TriggerHostileCloseCombat(soul, null);
            };
        }
    }
}
