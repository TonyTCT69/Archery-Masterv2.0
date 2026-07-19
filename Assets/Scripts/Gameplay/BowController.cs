using UnityEngine;
using UnityEngine.InputSystem;
using ArcheryMaster.Core;

namespace ArcheryMaster.Gameplay
{
    /// <summary>Reads a pointer drag and launches one arrow at a time.</summary>
    [DisallowMultipleComponent]
    public sealed class BowController : MonoBehaviour
    {
        [Header("Scene references")]
        [SerializeField] private Camera gameplayCamera;
        [SerializeField] private Transform arrowSpawnPoint;
        [SerializeField] private ArrowProjectile arrowPrefab;
        [SerializeField] private TrajectoryPreview trajectoryPreview;
        [SerializeField] private GameManager gameManager;
        [SerializeField] private WorldBounds worldBounds;

        [Header("Input actions")]
        [Tooltip("A Vector2 action bound to Pointer/position.")]
        [SerializeField] private InputActionReference pointerPositionAction;
        [Tooltip("A Button action bound to Pointer/press.")]
        [SerializeField] private InputActionReference pointerPressAction;

        [Header("Aiming")]
        [SerializeField, Min(1f)] private float maximumDragDistance = 250f;
        [SerializeField, Min(0f)] private float interactionRadius = 180f;
        [SerializeField] private bool invertDragDirection = true;

        [Header("Shot")]
        [SerializeField, Min(0f)] private float minimumImpulse = 2f;
        [SerializeField, Min(0f)] private float maximumImpulse = 18f;
        [SerializeField, Min(0f)] private float timeBetweenShots = 0.25f;

        private Vector2 dragStartScreenPosition;
        private Vector2 aimDirection = Vector2.right;
        private ArrowProjectile activeArrow;
        private float currentImpulse;
        private float nextAllowedShotTime;
        private bool isAiming;

        public bool CanShoot => !isAiming && activeArrow == null && Time.time >= nextAllowedShotTime;
        public float CurrentImpulse => currentImpulse;
        public float NormalizedPower => maximumImpulse > 0f ? currentImpulse / maximumImpulse : 0f;

        private void Reset()
        {
            gameplayCamera = Camera.main;
            arrowSpawnPoint = transform;
            trajectoryPreview = GetComponent<TrajectoryPreview>();
        }

        private void OnEnable()
        {
            if (pointerPositionAction == null || pointerPressAction == null || gameplayCamera == null ||
                arrowSpawnPoint == null || arrowPrefab == null || gameManager == null || worldBounds == null)
            {
                Debug.LogError("BowController requires its input actions, camera, spawn point, arrow prefab, GameManager, and WorldBounds references.", this);
                enabled = false;
                return;
            }

            pointerPositionAction.action.Enable();
            pointerPressAction.action.Enable();
            pointerPressAction.action.started += OnPressStarted;
            pointerPressAction.action.canceled += OnPressCanceled;
        }

        private void OnDisable()
        {
            if (pointerPressAction != null)
            {
                pointerPressAction.action.started -= OnPressStarted;
                pointerPressAction.action.canceled -= OnPressCanceled;
                pointerPressAction.action.Disable();
            }

            pointerPositionAction?.action.Disable();
            CancelAim();
            UnsubscribeFromArrow();
        }

        private void Update()
        {
            if (isAiming)
            {
                UpdateAim(pointerPositionAction.action.ReadValue<Vector2>());
            }
        }

        private void OnPressStarted(InputAction.CallbackContext context)
        {
            if (!CanShoot || gameManager == null || gameplayCamera == null ||
                arrowSpawnPoint == null || arrowPrefab == null || !gameManager.TryBeginAiming())
            {
                return;
            }

            Vector2 pointerPosition = pointerPositionAction.action.ReadValue<Vector2>();
            Vector2 bowScreenPosition = gameplayCamera.WorldToScreenPoint(arrowSpawnPoint.position);
            if (interactionRadius > 0f && Vector2.Distance(pointerPosition, bowScreenPosition) > interactionRadius)
            {
                gameManager.CancelAiming();
                return;
            }

            dragStartScreenPosition = pointerPosition;
            currentImpulse = 0f;
            isAiming = true;
            UpdateAim(pointerPosition);
        }

        private void OnPressCanceled(InputAction.CallbackContext context)
        {
            if (!isAiming)
            {
                return;
            }

            isAiming = false;
            trajectoryPreview?.Hide();

            if (currentImpulse < minimumImpulse)
            {
                currentImpulse = 0f;
                gameManager.CancelAiming();
                return;
            }

            if (!gameManager.TryLaunchArrow())
            {
                return;
            }

            activeArrow = Instantiate(arrowPrefab, arrowSpawnPoint.position, Quaternion.identity);
            activeArrow.FlightEnded += OnArrowFlightEnded;
            activeArrow.Configure(gameManager, worldBounds);
            activeArrow.Launch(aimDirection * currentImpulse);
            nextAllowedShotTime = Time.time + timeBetweenShots;
        }

        private void UpdateAim(Vector2 currentScreenPosition)
        {
            Vector2 drag = currentScreenPosition - dragStartScreenPosition;
            float dragDistance = Mathf.Min(drag.magnitude, maximumDragDistance);
            float normalizedPower = dragDistance / maximumDragDistance;
            currentImpulse = Mathf.Lerp(0f, maximumImpulse, normalizedPower);

            if (drag.sqrMagnitude > 0.001f)
            {
                aimDirection = (invertDragDirection ? -drag : drag).normalized;
            }

            if (trajectoryPreview != null)
            {
                float mass = arrowPrefab.CachedRigidbody.mass;
                Vector2 initialVelocity = aimDirection * (currentImpulse / mass);
                trajectoryPreview.Show(arrowSpawnPoint.position, initialVelocity, arrowPrefab.GravityScale);
            }
        }

        private void OnArrowFlightEnded(ArrowProjectile arrow)
        {
            if (arrow != activeArrow)
            {
                return;
            }

            UnsubscribeFromArrow();
            activeArrow = null;
        }

        private void UnsubscribeFromArrow()
        {
            if (activeArrow != null)
            {
                activeArrow.FlightEnded -= OnArrowFlightEnded;
            }
        }

        private void CancelAim()
        {
            isAiming = false;
            trajectoryPreview?.Hide();
            gameManager?.CancelAiming();
        }

        public void SetControlEnabled(bool controlEnabled)
        {
            if (controlEnabled)
            {
                enabled = true;
                return;
            }

            CancelAim();
            enabled = false;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            maximumDragDistance = Mathf.Max(1f, maximumDragDistance);
            maximumImpulse = Mathf.Max(minimumImpulse, maximumImpulse);
        }
#endif
    }
}
