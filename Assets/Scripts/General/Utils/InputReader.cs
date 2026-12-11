using General.Player;
using System;
using UnityEngine;
using UnityEngine.InputSystem;


namespace General.Utils
{
    public class InputReader : MonoBehaviour
    {
        private const float DIRECTION_EPSILON = 0.0001f;

        [SerializeField] private PlayerInput _playerInput;
        [SerializeField] private GameObject _uiInput;

        private const float JumpHoldThresholdSqr = 0.25f;

        private InputAction _moveAction;
        private InputAction _stickFireAction;
        private InputAction _mouseFireAction;
        private InputAction _mousePositionAction;
        private InputAction _jumpAction;

        private bool _isMouseFiring;
        private Vector2 _lastMouseDirection;
        private static bool _jumpWasHeld;
        private static InputReader _instance;

        private static bool _isInputLocked;
        private static Vector2 _moveDirection;
        private static event Action<bool> OnInputLockChanged;

        public static Vector2 MoveDirection
        {
            get => _isInputLocked ? Vector2.zero : _moveDirection;
            private set => _moveDirection = value;
        }

        public static bool IsInputLocked
        {
            get => _isInputLocked;
            set
            {
                if (_isInputLocked == value)
                    return;

                _isInputLocked = value;

                if (_isInputLocked)
                    InvokeFire(Vector2.zero);

                OnInputLockChanged?.Invoke(_isInputLocked);
            }
        }

        public static Action<Vector2> OnFire;


        public static bool ConsumeJumpPressed()
        {
            if (_instance == null || !PlayerControlMode.JumpOnly || IsInputLocked)
            {
                _jumpWasHeld = false;
                return false;
            }

            bool held = _instance.IsJumpHeld();
            bool pressed = held && !_jumpWasHeld;
            _jumpWasHeld = held;
            return pressed;
        }


        private void Awake()
        {
            _instance = this;
            _moveAction = _playerInput.actions["Move"];
            _stickFireAction = _playerInput.actions["Fire"];
            _mouseFireAction = _playerInput.actions["MouseFire"];
            _mousePositionAction = _playerInput.actions["MousePosition"];
            _jumpAction = _playerInput.actions.FindAction("Jump", throwIfNotFound: false);
        }


        private void Start()
        {
            if (!Application.isMobilePlatform)
                _uiInput.SetActive(false);
        }


        private void OnEnable()
        {
            _moveAction.performed += OnInputMove;
            _moveAction.canceled += OnInputMove;

            _stickFireAction.performed += OnStickFireInput;
            _stickFireAction.canceled += OnStickFireCanceled;

            _mouseFireAction.started += OnMouseFireStarted;
            _mouseFireAction.canceled += OnMouseFireCanceled;

            OnInputLockChanged += HandleInputLockChanged;
        }


        private void OnDisable()
        {
            _moveAction.performed -= OnInputMove;
            _moveAction.canceled -= OnInputMove;

            _stickFireAction.performed -= OnStickFireInput;
            _stickFireAction.canceled -= OnStickFireCanceled;

            _mouseFireAction.started -= OnMouseFireStarted;
            _mouseFireAction.canceled -= OnMouseFireCanceled;

            OnInputLockChanged -= HandleInputLockChanged;

            // не лишаємо "затиснутий" стан після вимкнення/зміни сцени
            if (_isMouseFiring)
                StopMouseFire();

            MoveDirection = Vector2.zero;
        }


        private void Update()
        {
            if (_isInputLocked || !_isMouseFiring)
                return;

            if (!TryGetMouseDirection(out Vector2 direction))
                return;

            // шлемо подію лише коли напрямок змінився (як і зі стіком)
            if ((direction - _lastMouseDirection).sqrMagnitude < DIRECTION_EPSILON)
                return;

            _lastMouseDirection = direction;
            Fire(direction);
        }


        private void OnInputMove(InputAction.CallbackContext context)
        {
            MoveDirection = context.ReadValue<Vector2>();
        }


        private void Fire(Vector2 direction)
        {
            if (_isInputLocked || PlayerControlMode.JumpOnly)
                return;

            InvokeFire(direction.normalized);
        }


        private static void InvokeFire(Vector2 direction)
        {
            if (OnFire == null)
                return;

            Delegate[] handlers = OnFire.GetInvocationList();
            for (int i = 0; i < handlers.Length; i++)
            {
                if (handlers[i].Target is UnityEngine.Object target && target == null)
                {
                    OnFire -= (Action<Vector2>)handlers[i];
                    continue;
                }

                ((Action<Vector2>)handlers[i]).Invoke(direction);
            }
        }


        private bool IsJumpHeld()
        {
            if (_jumpAction != null && _jumpAction.IsPressed())
                return true;

            if (_mouseFireAction != null && _mouseFireAction.IsPressed())
                return true;

            if (_stickFireAction != null &&
                _stickFireAction.ReadValue<Vector2>().sqrMagnitude > JumpHoldThresholdSqr)
                return true;

            if (_moveAction != null &&
                _moveAction.ReadValue<Vector2>().sqrMagnitude > JumpHoldThresholdSqr)
                return true;

            return false;
        }


        private void HandleInputLockChanged(bool locked)
        {
            if (locked || _stickFireAction == null)
                return;

            _lastMouseDirection = Vector2.zero;

            Vector2 stick = _stickFireAction.ReadValue<Vector2>();
            if (stick.sqrMagnitude < DIRECTION_EPSILON)
                return;

            Fire(stick);
        }


        private void OnStickFireInput(InputAction.CallbackContext context)
        {
            Fire(context.ReadValue<Vector2>());
        }


        private void OnStickFireCanceled(InputAction.CallbackContext context)
        {
            // якщо мишею стріляємо, стік не має зупиняти вогонь
            if (!_isMouseFiring)
                Fire(Vector2.zero);
        }


        private void OnMouseFireStarted(InputAction.CallbackContext context)
        {
            _isMouseFiring = true;
            _lastMouseDirection = Vector2.zero; // примусово відправити перший напрямок у наступному Update
        }


        private void OnMouseFireCanceled(InputAction.CallbackContext context)
        {
            StopMouseFire();
        }


        private void StopMouseFire()
        {
            _isMouseFiring = false;
            _lastMouseDirection = Vector2.zero;
            Fire(Vector2.zero);
        }


        private bool TryGetMouseDirection(out Vector2 direction)
        {
            direction = Vector2.zero;

            Camera cam = Camera.main;
            PlayerNetwork localPlayer = PlayerNetwork.Local;

            if (cam == null || localPlayer == null)
                return false;

            Vector2 screenPosition = _mousePositionAction.ReadValue<Vector2>();

            Vector3 screenPoint = new Vector3(screenPosition.x, screenPosition.y, Mathf.Abs(cam.transform.position.z));
            Vector2 worldPosition = cam.ScreenToWorldPoint(screenPoint);

            direction = worldPosition - (Vector2)localPlayer.transform.position;

            return direction.sqrMagnitude >= DIRECTION_EPSILON;
        }
    }
}