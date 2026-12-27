using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;
using System.Text;
using System.Threading.Tasks;
using fire_ash_server.Enums;
using static fire_ash_server.Helpers;

namespace fire_ash_server
{
    internal class RollModifier
    {
        [JsonInclude] public RollType Type;
        [JsonInclude] public int Modifer;

        public RollModifier() { }

        public RollModifier(RollType rollType, int modifer)
        {
            Type = rollType;
            Modifer = modifer;
        }

        public override string ToString() 
        {
            return $"{Description(Type)} {Modifer:+0;-0;0}";
        }
    }
}
