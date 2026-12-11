using DG.Tweening;
using TMPro;
using UnityEngine;


namespace UI.MiniGames
{
    /// <summary>
    /// Pops a label in and out at the center. Shared by GO! and Game Over!.
    /// Time is supplied by the caller so every client can sample the same moment.
    /// </summary>
    [RequireComponent(typeof(TextMeshProUGUI))]
    public class CenterPopText : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI _label;
        [SerializeField] private float _appearDuration = 0.18f;
        [SerializeField] private float _holdDuration = 0.85f;
        [SerializeField] private float _disappearDuration = 0.28f;
        [SerializeField] private float _fromScale = 0.4f;
        [SerializeField] private float _toScale = 1.3f;
        [SerializeField] private Ease _appearEase = Ease.OutBack;
        [SerializeField] private Ease _disappearEase = Ease.InCubic;
        [SerializeField] private float _outlineWidth = 0.18f;
        [SerializeField] private Color _outlineColor = new Color(0.08f, 0.08f, 0.08f, 1f);

        private RectTransform _rect;
        private Color _baseColor = Color.white;

        public float Duration => _appearDuration + _holdDuration + _disappearDuration;


        private void Awake()
        {
            if (_label == null)
                _label = GetComponent<TextMeshProUGUI>();

            _rect = (RectTransform)transform;
            _baseColor = _label != null ? _label.color : Color.white;
            _label.raycastTarget = false;

            if (_outlineWidth > 0f)
            {
                _label.outlineWidth = _outlineWidth;
                _label.outlineColor = _outlineColor;
                _label.extraPadding = true;
            }

            Hide();
        }


        public void SetText(string value)
        {
            if (_label != null)
                _label.text = value;
        }


        public void Hide()
        {
            ApplyVisual(0f, 0f, _fromScale);
        }


        public void Apply(float time)
        {
            if (_label == null)
                return;

            if (time < 0f || time >= Duration)
            {
                Hide();
                return;
            }

            float appearEnd = _appearDuration;
            float holdEnd = appearEnd + _holdDuration;

            float alpha;
            float scale;

            if (time < appearEnd)
            {
                float t = appearEnd <= 0f ? 1f : time / appearEnd;
                float eased = DOVirtual.EasedValue(0f, 1f, t, _appearEase);
                alpha = Mathf.Clamp01(eased);
                scale = Mathf.LerpUnclamped(_fromScale, 1f, eased);
            }
            else if (time < holdEnd)
            {
                alpha = 1f;
                scale = 1f;
            }
            else
            {
                float t = _disappearDuration <= 0f ? 1f : (time - holdEnd) / _disappearDuration;
                float eased = DOVirtual.EasedValue(0f, 1f, t, _disappearEase);
                alpha = 1f - Mathf.Clamp01(eased);
                scale = Mathf.LerpUnclamped(1f, _toScale, eased);
            }

            ApplyVisual(0f, alpha, scale);
        }


        private void ApplyVisual(float x, float alpha, float scale)
        {
            if (_rect == null)
                _rect = (RectTransform)transform;

            Vector2 position = _rect.anchoredPosition;
            position.x = x;
            _rect.anchoredPosition = position;
            _rect.localScale = new Vector3(scale, scale, 1f);

            if (_label == null)
                return;

            Color color = _baseColor;
            color.a = _baseColor.a * Mathf.Clamp01(alpha);
            _label.color = color;
        }
    }
}
