using General.Player;
using UnityEngine;


namespace General.MiniGames.Maze
{
    public class MazeShootingGate : MonoBehaviour
    {
        private void OnEnable()
        {
            PlayerControlMode.SetShootingEnabled(false);
        }


        private void OnDisable()
        {
            PlayerControlMode.SetShootingEnabled(true);
        }
    }
}
