using General.Player;
using UnityEngine;

namespace General.Bots
{
    public class BotAppearance : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _view;
        [SerializeField] private Sprite _red;
        [SerializeField] private Sprite _yellow;
        [SerializeField] private Sprite _green;

        private PlayerAvatar _avatar;
        private bool _applied;


        private void Awake()
        {
            if (_view == null)
                _view = GetComponentInChildren<SpriteRenderer>();

            _avatar = GetComponent<PlayerAvatar>();
        }


        private void OnEnable()
        {
            TryApply();
        }


        private void LateUpdate()
        {
            if (_applied)
            {
                enabled = false;
                return;
            }

            TryApply();
        }


        public void Apply(PlayerType type)
        {
            if (_view == null)
                _view = GetComponentInChildren<SpriteRenderer>();

            if (_view == null)
                return;

            _applied = true;
            Sprite sprite = SpriteFor(type);

            if (sprite != null)
                _view.sprite = sprite;
        }


        private void TryApply()
        {
            if (_applied || _avatar == null || _avatar.Object == null || !_avatar.Object.IsValid)
                return;

            Apply(_avatar.PlayerType);
        }


        private Sprite SpriteFor(PlayerType type)
        {
            switch (type)
            {
                case PlayerType.Red:
                    return _red;
                case PlayerType.Yellow:
                    return _yellow;
                case PlayerType.Green:
                    return _green;
                default:
                    return null;
            }
        }
    }
}
