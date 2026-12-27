using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using fire_ash_server.Enums;

namespace fire_ash_server.Abstract_Entities
{
    internal class BuffDebuff
    {
        [JsonInclude] public string Name;
        [JsonInclude] public bool Unique = true;
        [JsonInclude] public Condition? Condition;
        [JsonInclude] public int Turns;
        [JsonInclude] public bool UnlimitedTurn;
        [JsonInclude] public Effect? Effect;

        public BuffDebuff() { }
        
        public BuffDebuff(string name, int turns, Effect effect)
        {
            Name = name;
            Turns = turns;
            Effect = effect;
        }

        public BuffDebuff(string name, Condition condition, int turns, Effect effect)
        {
            Name = name;
            Condition = condition;
            Turns = turns;
            Effect = effect;

        }

        public BuffDebuff(string name, Condition condition, int turns)
        {
            Name = name;
            Condition = condition;
            Turns = turns;
        }
    }
}
