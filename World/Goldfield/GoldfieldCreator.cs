using System;
using System.Collections.Generic;
using fire_ash_server.Enums;
using fire_ash_server.Props;
using fire_ash_server.World.BioMechWorld.Complex;
using System.Text.Json;
using static fire_ash_server.Helpers;
using System.Text.Json.Serialization;

namespace fire_ash_server.World.Goldfield
{
    internal class GoldfieldCreator
    {
        public static Room Create(bool initProps)
        {
            SetFactions();
            return GoldfieldSquare.Create(initProps);
        }

        private static void SetFactions()
        {
            foreach (FactionKey faction in Enum.GetValues<FactionKey>())
                if (faction != FactionKey.Wolves)
                    Relationship.Set(FactionKey.Wolves, faction, -5);
        }
    }
}
