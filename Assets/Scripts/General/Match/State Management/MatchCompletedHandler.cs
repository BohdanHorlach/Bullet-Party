using Fusion;
using General.MiniGames;
using General.Player;
using Network;
using System.Collections.Generic;
using UI.MiniGames;
using UnityEngine;


namespace General.Match.StateManagement
{
    public class MatchCompletedHandler : MonoBehaviour
    {
        [SerializeField] private float _pauseTime = 2f;
        [SerializeField] private int _lobbySceneIndex;
        [SerializeField] private int _finalSceneIndex = 6;
        [SerializeField] private ScoreRewardConfig _scoreRewards;
        private NetworkRunner _runner;
        private bool _loadingLobby;


        private void OnEnable()
        {
            if(_runner != null)
                VictoryNotifier.OnVictory -= OnLevelComplete;
        }


        private void OnDisable()
        {
            if (_runner != null)
                VictoryNotifier.OnVictory -= OnLevelComplete;

            MatchIntro.GameOverFinished -= LoadLobby;
        }


        private async void LoadLobby()
        {
            MatchIntro.GameOverFinished -= LoadLobby;
            CancelInvoke(nameof(LoadLobby));

            if (_loadingLobby || _runner == null || !_runner.IsSceneAuthority)
                return;

            _loadingLobby = true;

            try
            {
                int sceneIndex = IsFinalReached() ? _finalSceneIndex : _lobbySceneIndex;
                await NetworkBootstrap.Instance.SetNextScene(sceneIndex);
            }
            finally
            {
                _loadingLobby = false;
            }
        }


        private void CalculateRating(Dictionary<PlayerType, int> rateInfo)
        {
            if (!_runner.IsSceneAuthority)
                return;

            Dictionary<PlayerType, int> normalized =
                PlayerScoreCalculator.Normalize(rateInfo, _scoreRewards);

            foreach (var score in normalized)
            {
                MatchRanking.Instance.AddScore(
                    score.Key,
                    score.Value
                );
            }
        }


        private bool IsFinalReached()
        {
            return MatchRanking.Instance != null
                && _scoreRewards != null
                && MatchRanking.Instance.AnyScoreAtLeast(_scoreRewards.FinalScore);
        }


        private void OnLevelComplete(Dictionary<PlayerType, int> rateInfo)
        {
            CalculateRating(rateInfo);

            if (_loadingLobby)
                return;

            if (MatchIntro.Instance != null)
            {
                MatchIntro.GameOverFinished -= LoadLobby;
                MatchIntro.GameOverFinished += LoadLobby;
                return;
            }

            Invoke(nameof(LoadLobby), _pauseTime);
        }


        public void Initialize(NetworkRunner runner)
        {
            _runner = runner;
            VictoryNotifier.OnVictory += OnLevelComplete;
        }


        public void ResetRunner()
        {
            _runner = null;
            _loadingLobby = false;
            CancelInvoke(nameof(LoadLobby));
            MatchIntro.GameOverFinished -= LoadLobby;
            VictoryNotifier.OnVictory -= OnLevelComplete;
        }
    }
}