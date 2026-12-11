using UnityEngine;

namespace General.Bots
{
    public class BotProfile : MonoBehaviour
    {
        public BotDifficulty Difficulty { get; private set; }
        public BotSkill Skill { get; private set; }
        public bool HoldsZone { get; private set; }
        public bool Assigned { get; private set; }


        public void Assign(BotDifficulty difficulty, bool holdsZone)
        {
            if (Assigned)
                return;

            Difficulty = difficulty;
            Skill = BotSkill.For(difficulty);
            HoldsZone = holdsZone;
            Assigned = true;
        }
    }
}
