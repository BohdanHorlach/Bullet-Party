using Network;
using UnityEngine;
using UnityEngine.UI;


namespace General.Match.Final
{
    public class FinalExitButton : MonoBehaviour
    {
        [SerializeField] private Button _button;

        private bool _leaving;


        private void Awake()
        {
            if (_button == null)
                _button = GetComponent<Button>();

            if (_button != null)
                _button.onClick.AddListener(Exit);
        }


        private void OnDestroy()
        {
            if (_button != null)
                _button.onClick.RemoveListener(Exit);
        }


        private void Exit()
        {
            if (_leaving || NetworkBootstrap.Instance == null)
                return;

            _leaving = true;
            _ = NetworkBootstrap.Instance.LeaveSession();
        }
    }
}
