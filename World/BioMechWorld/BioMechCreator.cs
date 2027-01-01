using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using fire_ash_server.Dialogue;
using fire_ash_server.Enums;
using fire_ash_server.Props.Items;
using fire_ash_server.Props;
using fire_ash_server.Moves;
using fire_ash_server.Props.Items.Weapons;
using static fire_ash_server.Helpers;
using fire_ash_server.World.BioMechWorld.Complex;

namespace fire_ash_server.World.BioMechWorld
{
    internal class BioMechCreator
    {
        public CreationChamber StartingRoom { get; }
        public BioMechCreator()
        {
            Program.GlobalVariables = new GlobalVariables();
            SetFactions();
            StartingRoom = new CreationChamber();
        }

        public void SetStartingStats(Character player)
        {
            player.Strength = 14;
            player.Dexterity = 13;
            player.Constition = 11;
            player.Intelligence = 12;
            player.Wisdom = 10;
            player.Charisma = 10;
            player.HP = 15;
            player.CurrentHP = player.HP;
        }

        public void SetFactions()
        {
            Relationship.Set(FactionKey.Players, FactionKey.Technomancers, 13);
            Relationship.Set(FactionKey.Technomancers, FactionKey.TechnomancersDefenceSystem, 18);
            Relationship.Set(FactionKey.Players, FactionKey.TechnomancersDefenceSystem, 6);
            Relationship.Set(FactionKey.Players, FactionKey.Wilders, -1);
        }
    }
}
