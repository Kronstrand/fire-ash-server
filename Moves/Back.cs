using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using fire_ash_server.Enums;
using fire_ash_server.Props;

namespace fire_ash_server.Moves
{

    internal class Back : Move
    {
        public static string DefaultDescription = "Back..";

        public Back(Soul soul) : base(MoveKey.q.ToString(), DefaultDescription)
        {
            Type = MoveType.MinorAction;
            AllowedInTrade = true;

            Action = async () =>
            {
                Prop? xLookedAt = soul.Character.LookAt;
                if (xLookedAt != null)
                {
                    soul.Character.LookBack();
                    await soul.SendAsync(soul.Character.Name + " stops looking " + xLookedAt.GetLightEffectedName("at ", "into the ", true, soul.Character) + ".");
                }
            };
        }
    }
}
