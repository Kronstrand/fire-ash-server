using System.Text.Json.Serialization;
using fire_ash_server.Enums;

namespace fire_ash_server
{
    internal class CreatureTypeModifier
    {
        [JsonInclude] public CreatureType Type;
        [JsonInclude] public int Modifier;

        public CreatureTypeModifier() { }

        public CreatureTypeModifier(CreatureType type, int modifier)
        {
            Type = type;
            Modifier = modifier;
        }

        public override string ToString()
        {
            return $"{Modifier:+0;-0;0} vs {Helpers.GetPluralizedName(Type.ToString().ToLowerInvariant())}";
        }
    }
}
