using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using fire_ash_server.Props;

namespace fire_ash_server.Abstract_Entities
{
    internal class ToxicRelationship
    {
        public Character ToxicCharacter;
        public bool ToxicCharacterIsInitiator;
        public bool IsAttack;
        
        public ToxicRelationship(Character toxicCharacter, bool toxicCharacterIsInitiator, bool isAttack = false)
        {
            ToxicCharacter = toxicCharacter;
            ToxicCharacterIsInitiator = toxicCharacterIsInitiator;
            IsAttack = isAttack;
        }
    }
}
