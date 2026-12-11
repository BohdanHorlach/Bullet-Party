using UnityEngine;


namespace General.MiniGames
{
    [CreateAssetMenu(fileName = "Score Reward Config", menuName = "Bullet Party/Score Reward Config")]
    public class ScoreRewardConfig : ScriptableObject
    {
        [SerializeField, Tooltip("Очки за місце. Перший елемент — 1 місце.")]
        private int[] _rewardsByPlace = { 500, 250, 100, 0 };

        [SerializeField, Tooltip("Загальний рейтинг, з якого гра переходить на фінал.")]
        private int _finalScore = 1000;


        public int FinalScore => _finalScore;


        public int RewardForPlace(int placeIndex)
        {
            if (_rewardsByPlace == null || _rewardsByPlace.Length == 0 || placeIndex < 0)
                return 0;

            if (placeIndex >= _rewardsByPlace.Length)
                return 0;

            return _rewardsByPlace[placeIndex];
        }
    }
}
