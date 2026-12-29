using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using fire_ash_server.Enums;
using fire_ash_server.Props.Items;
using static fire_ash_server.Helpers;

namespace fire_ash_server
{
    internal class Damage
    {
        private readonly string amountText;
        public int Amount { get; }
        public DamageType DamageType;

        public Damage(Roll dmgRoll, DamageType damageType) : this(dmgRoll.GetSum(), damageType)
        {
            amountText = dmgRoll.ToString();
        }

        public Damage(int amount, DamageType damageType, double multiplier = 1)
        {
            Amount = (int)Math.Floor(amount * multiplier);
            amountText = Amount.ToString();
            DamageType = damageType;
        }
        public override string ToString() 
        {
            if (DamageType == DamageType.None)
                return $"{amountText} damage";

            return $"{amountText} {Description(DamageType).ToLower()} damage";
        }
    }
}
