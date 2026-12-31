using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;
using System.Text;
using System.Threading.Tasks;
using fire_ash_server.Enums;

namespace fire_ash_server
{
    internal class Effect
    {
        [JsonInclude] public string Name = "";
        [JsonInclude] public DamageType? DamageImmunity;
        [JsonInclude] public int DexterityBonus;
        [JsonInclude] public List<RollModifier> rollModifiers = new List<RollModifier>();
        [JsonInclude] public Light LightRadiusModifer = Light.None;
        [JsonInclude] public Light LightPointerModifer = Light.None;

        public Effect() { }

        public Effect(string name)
        {
            Name = name;
        }
    }
}
