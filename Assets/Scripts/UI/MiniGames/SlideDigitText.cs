using DG.Tweening;
using TMPro;
using UnityEngine;


namespace UI.MiniGames
{
    /// <summary>
    /// Slides a countdown digit in from the right and out to the left.
    /// Time is supplied by the caller so every client samples the same frame.
    /// </summary>
    [RequireComponent(typeof(TextMeshProUGUI))]
    public class SlideDigitText : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI _label;
        [SerializeField] private float _travel = 300f;
        [SerializeField] private float _fromScale = 0.86f;
        [SerializeField] private float _inDuration = 0.18f;
        [SerializeField] private float _holdDuration = 0.55f;
        [SerializeField] private float _outDuration = 0.2f;
        [SerializeField] private Ease _inEase = Ease.OutCubic;
        [SerializeField] private Ease _outEase = Ease.InCubic;
        [SerializeField] private float _outlineWidth = 0.18f;
        [SerializeField] private Color _outlineColor = new Color(0.08f, 0.08f, 0.08f, 1f);

        private RectTransform _rect;
        private Color _baseColor = Color.white;

        public float StepDuration => _inDuration + _holdDuration + _outDuration;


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


        public void Hide()
        {
            ApplyVisual(_travel, 0f, _fromScale);
        }


        public void Apply(string text, float time)
        {
            if (_label == null)
                return;

            if (time < 0f || time >= StepDuration)
            {
                Hide();
                return;
            }

            _label.text = text;

            float inEnd = _inDuration;
            float holdEnd = inEnd + _holdDuration;
            float x;
            float alpha;
            float scale;

            if (time < inEnd)
            {
                float t = inEnd <= 0f ? 1f : time / inEnd;
                float eased = DOVirtual.EasedValue(0f, 1f, t, _inEase);
                x = Mathf.Lerp(_travel, 0f, eased);
                alpha = Mathf.Clamp01(eased);
                scale = Mathf.Lerp(_fromScale, 1f, eased);
            }
            else if (time < holdEnd)
            {
                x = 0f;
                alpha = 1f;
                scale = 1f;
            }
            else
            {
                float t = _outDuration <= 0f ? 1f : (time - holdEnd) / _outDuration;
                float eased = DOVirtual.EasedValue(0f, 1f, t, _outEase);
                x = Mathf.Lerp(0f, -_travel, eased);
                alpha = 1f - Mathf.Clamp01(eased);
                scale = Mathf.Lerp(1f, _fromScale, eased);
            }

            ApplyVisual(x, alpha, scale);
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
