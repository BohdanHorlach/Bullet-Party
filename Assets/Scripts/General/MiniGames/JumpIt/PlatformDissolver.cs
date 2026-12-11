using Fusion;
using General.Match.StateManagement;
using UnityEngine;

namespace General.MiniGames.JumpIt
{
    public class PlatformDissolver : JumpItTrapBase
    {
        public enum StepPhase
        {
            Idle,
            Warning,
            Hidden,
            Recovery,
        }

        private const int MaxPatternLength = 16;
        private const float FadeDuration = 0.28f;
        private const float RevealDuration = 0.28f;

        [SerializeField] private GameObject[] _platforms;
        [SerializeField] private int _patternLengthMin = 3;
        [SerializeField] private int _patternLengthMax = 5;
        // Warning is 0.8s, then the floor stays gone for 0.9s. A 1.25s jump has to start late in the warning.
        [SerializeField] private float _warningDuration = 0.8f;
        [SerializeField] private float _dissolveDuration = 0.9f;
        [SerializeField] private float _gapAfterReappear = 0.85f;

        [Networked, Capacity(4)] private NetworkArray<bool> States => default;
        [Networked, Capacity(MaxPatternLength)] private NetworkArray<int> PatternIndices => default;

        [Networked] private StepPhase Phase { get; set; }
        [Networked] private int PatternLength { get; set; }
        [Networked] private int PatternStep { get; set; }
        [Networked] private int CurrentPlatformIndex { get; set; }
        [Networked] private NetworkBool IsWarning { get; set; }
        [Networked] private float HiddenStartTime { get; set; }
        [Networked] private float RevealStartTime { get; set; }
        [Networked] private TickTimer PhaseTimer { get; set; }

        private SpriteRenderer[] _renderers;
        private Vector3[] _baseScales;
        private Color[] _baseColors;

        public static PlatformDissolver Instance { get; private set; }
        public int PlatformCount => _platforms?.Length ?? 0;


        private void Awake()
        {
            Instance = this;
            CacheVisuals();
        }


        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }


        public override void Spawned()
        {
            if (!HasStateAuthority)
                return;

            EnsureAllPlatformsActive();
        }


        public Transform GetPlatform(int index)
        {
            if (_platforms == null || index < 0 || index >= _platforms.Length)
                return null;

            GameObject platform = _platforms[index];
            return platform != null ? platform.transform : null;
        }


        public bool IsSolid(int platformIndex)
        {
            if (!IsBusy || Phase != StepPhase.Hidden)
                return true;

            return platformIndex != CurrentPlatformIndex;
        }


        public bool IsWarningOn(int platformIndex)
        {
            return IsBusy
                && IsWarning
                && Phase == StepPhase.Warning
                && platformIndex == CurrentPlatformIndex;
        }


        public override void StopImmediate()
        {
            if (!HasStateAuthority)
                return;

            IsWarning = false;
            Phase = StepPhase.Idle;
            EnsureAllPlatformsActive();
            base.StopImmediate();
        }


        protected override void OnActivated()
        {
            if (_platforms == null || _platforms.Length == 0)
            {
                CompleteTrap();
                return;
            }

            PatternLength = Random.Range(_patternLengthMin, _patternLengthMax + 1);
            PatternLength = Mathf.Min(PatternLength, MaxPatternLength);

            for (int i = 0; i < PatternLength; i++)
                PatternIndices.Set(i, Random.Range(0, _platforms.Length));

            PatternStep = 0;
            Phase = StepPhase.Idle;
            IsWarning = false;
            PhaseTimer = default;
            IsBusy = true;
            EnsureAllPlatformsActive();
        }


        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority || !IsBusy)
                return;

            if (GamePause.IsPaused)
            {
                PhaseTimer = GamePause.Hold(Runner, PhaseTimer);
                return;
            }

            if (Phase == StepPhase.Idle)
            {
                BeginWarning();
                return;
            }

            if (!PhaseTimer.Expired(Runner))
                return;

            AdvancePhase();
        }


        public override void Render()
        {
            if (_platforms == null)
                return;

            if (_renderers == null || _renderers.Length != _platforms.Length)
                CacheVisuals();

            int count = Mathf.Min(_platforms.Length, States.Length);
            bool hiding = IsBusy && Phase == StepPhase.Hidden;
            for (int i = 0; i < count; i++)
                DrawPlatform(i, !hiding || States[i]);
        }


        private void BeginWarning()
        {
            CurrentPlatformIndex = PatternIndices.Get(PatternStep);
            CurrentPlatformIndex = Mathf.Clamp(CurrentPlatformIndex, 0, _platforms.Length - 1);
            IsWarning = true;
            Phase = StepPhase.Warning;
            PhaseTimer = TickTimer.CreateFromSeconds(Runner, _warningDuration);
        }


        private void AdvancePhase()
        {
            switch (Phase)
            {
                case StepPhase.Warning:
                    States.Set(CurrentPlatformIndex, false);
                    IsWarning = false;
                    HiddenStartTime = Runner.SimulationTime;
                    Phase = StepPhase.Hidden;
                    PhaseTimer = TickTimer.CreateFromSeconds(Runner, _dissolveDuration);
                    break;

                case StepPhase.Hidden:
                    States.Set(CurrentPlatformIndex, true);
                    RevealStartTime = Runner.SimulationTime;
                    Phase = StepPhase.Recovery;
                    PhaseTimer = TickTimer.CreateFromSeconds(Runner, _gapAfterReappear);
                    break;

                case StepPhase.Recovery:
                    PatternStep++;

                    if (PatternStep >= PatternLength)
                    {
                        Phase = StepPhase.Idle;
                        IsWarning = false;
                        EnsureAllPlatformsActive();
                        CompleteTrap();
                    }
                    else
                    {
                        BeginWarning();
                    }

                    break;
            }
        }


        private void EnsureAllPlatformsActive()
        {
            for (int i = 0; i < _platforms.Length && i < States.Length; i++)
                States.Set(i, true);
        }


        private void DrawPlatform(int index, bool solid)
        {
            SpriteRenderer renderer = _renderers != null && index < _renderers.Length
                ? _renderers[index]
                : null;
            Transform platform = _platforms[index] != null ? _platforms[index].transform : null;

            if (renderer == null || platform == null)
                return;

            if (!solid)
            {
                DrawDissolved(index, renderer, platform);
                return;
            }

            if (IsWarning && index == CurrentPlatformIndex)
            {
                float wave = 0.5f + 0.5f * Mathf.Sin(Time.time * 16f);
                renderer.color = Color.Lerp(
                    _baseColors[index],
                    new Color(1f, 0.12f, 0.12f, _baseColors[index].a),
                    0.4f + 0.6f * wave);
                platform.localScale = _baseScales[index];
                return;
            }

            float sinceReveal = Runner.SimulationTime - RevealStartTime;
            if (Phase == StepPhase.Recovery
                && index == CurrentPlatformIndex
                && sinceReveal >= 0f
                && sinceReveal < RevealDuration)
            {
                float u = Mathf.Clamp01(sinceReveal / RevealDuration);
                float eased = 1f - Mathf.Pow(1f - u, 3f);
                float pop = 1f + Mathf.Sin(u * Mathf.PI) * 0.12f;
                Color color = _baseColors[index];
                color.a *= u;
                renderer.color = color;
                platform.localScale = _baseScales[index] * (Mathf.Lerp(0.35f, 1f, eased) * pop);
                return;
            }

            renderer.color = _baseColors[index];
            platform.localScale = _baseScales[index];
        }


        private void DrawDissolved(int index, SpriteRenderer renderer, Transform platform)
        {
            float fade = Mathf.Clamp01((Runner.SimulationTime - HiddenStartTime) / FadeDuration);
            Color hidden = Color.Lerp(_baseColors[index], new Color(1f, 0.15f, 0.15f, 1f), 0.65f);
            hidden.a = 1f - fade;
            renderer.color = hidden;
            platform.localScale = _baseScales[index] * Mathf.Lerp(1f, 0.45f, fade);
        }


        private void CacheVisuals()
        {
            if (_platforms == null)
                return;

            _renderers = new SpriteRenderer[_platforms.Length];
            _baseScales = new Vector3[_platforms.Length];
            _baseColors = new Color[_platforms.Length];

            for (int i = 0; i < _platforms.Length; i++)
            {
                GameObject platform = _platforms[i];
                if (platform == null)
                    continue;

                _baseScales[i] = platform.transform.localScale;
                SpriteRenderer renderer = platform.GetComponent<SpriteRenderer>();
                _renderers[i] = renderer;
                _baseColors[i] = renderer != null ? renderer.color : Color.white;
            }
        }
    }
}
