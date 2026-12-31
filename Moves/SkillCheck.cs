using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using fire_ash_server.Enums;
using fire_ash_server.Props;
using static fire_ash_server.Helpers;

namespace fire_ash_server.Moves
{
    internal class SkillCheck : Move
    {
        public SkillNumber SkillNumber { get; set; }
        private Func<Soul, Task<string>?> successFunc;
        private Func<Soul, Task<string>?>? failFunc;
        public bool IsPersonal = true;
        public string? BeforeRollMessage { get; init; }

        public SkillCheck(string? key, string description, SkillNumber skillNumber, bool isPersonal, Func<Soul, Task<string>?> successFunc, Func<Soul, Task<string>?>? failFunc) : base(GetKey(key, skillNumber.Skill), description)
        {
            Range = RangeType.RangeSingleTarget;
            SkillNumber = skillNumber;
            IsPersonal = isPersonal;
            Repeatable = false;
            this.successFunc = successFunc;
            this.failFunc = failFunc;
        }

        private static string GetKey(string? key, Skill skill)
        {
            if (key != null)
                return key;

            if (skill == Skill.Religion)
                return "r";
            else if (skill == Skill.Hacking)
                return "h";
            else return "s";
        }

        public SkillCheck(Soul soul, Prop prop, string? key, string description, SkillNumber skillNumber, bool isPersonal, Func<Soul, Task<string>?> successFunc, Func<Soul, Task<string>?>? failFunc) : base(GetKey(key, skillNumber.Skill), CreateDescription(description, skillNumber.Skill))
        {
            Range = RangeType.RangeSingleTarget;
            SkillNumber = skillNumber;
            IsPersonal = isPersonal;
            Repeatable = true;
            this.successFunc = successFunc;
            this.failFunc = failFunc;
            Action = CreateAction(soul);
            Prop = prop;
            PropPosition = prop.GetPropPosition();
        }

        public override SkillCheck CreatePossibleMove(Soul soul, Prop prop)
        {
            SkillCheck possibleMove = (SkillCheck)base.CreatePossibleMove(soul, prop);
            possibleMove.Description = CreateDescription(Description, SkillNumber.Skill);
            possibleMove.Action = possibleMove.CreateAction(soul);
            return possibleMove;
        }

        public static string CreateDescription(string description, Skill skill)
        {
            return $"{description} ({skill})";
        }

        private Func<Task> CreateAction(Soul soul)
        {

            return async () =>
            {
                if (BeforeRollMessage != null)
                    await soul.SendAsync($"{soul.Character.Name} {BeforeRollMessage}", IsPersonal);

                Roll roll = new Roll(soul.Character.GetModifer(SkillNumber.Skill), RollType.SkillCheck, soul.Character);

                bool sucess = roll.GetSum() >= SkillNumber.number;
                await MessageHandler(sucess, soul, roll);         
            };
        }

        private async Task MessageHandler(bool success, Soul soul, Roll roll)
        {
            string check = Key == MoveKey.f.ToString() ? " to flee" : "";
            if (IsMovement)
                check += $" ({SkillNumber.Skill} vs DC {SkillNumber.number})";
            string rollMessage = $"{soul.Character.Name} rolls {roll}{check} and {(success ? "succeeds" : "fails")}.";

            await soul.SendAsync(rollMessage, IsPersonal);


            Task<string>? result = null;
            if (success)
                result = successFunc(soul);
            else if (failFunc != null)
                result = failFunc(soul);
            else
                return;

            if (result != null) { 
                string resultString = await result;
                if (resultString != "")
                    await soul.SendAsync(resultString, IsPersonal);
            }
            
        }
    }
}

