using System;
using ArcheryMaster.Core;
using UnityEngine;

namespace ArcheryMaster.Gameplay
{
    /// <summary>Controls an arrow in flight and exposes a future-friendly sticking API.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D), typeof(SpriteRenderer))]
    public sealed class ArrowProjectile : MonoBehaviour
    {
        [Header("Flight")]
        [SerializeField, Min(0f)] private float gravityScale = 1f;
        [SerializeField, Min(0f)] private float minimumSpeedToRotate = 0.05f;
        [SerializeField] private float spriteAngleOffset;

        [Header("Stopping")]
        [Tooltip("Time spent below the rotation speed before the flight is considered finished. Zero disables automatic stopping.")]
        [SerializeField, Min(0f)] private float lowSpeedStopDelay = 0.35f;
        [SerializeField] private Transform arrowTip;

        private Rigidbody2D body;
        private Collider2D arrowCollider;
        private float lowSpeedDuration;
        private GameManager gameManager;
        private WorldBounds worldBounds;
        private float outsideBoundsDuration;
        private bool impactHandled;

        public event Action<ArrowProjectile> FlightEnded;
        public event Action<ArrowProjectile, Collider2D> Hit;

        public Rigidbody2D CachedRigidbody => body != null ? body : body = GetComponent<Rigidbody2D>();
        public float GravityScale => gravityScale;
        public bool IsFlying { get; private set; }
        public bool IsStuck { get; private set; }

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            arrowCollider = GetComponent<Collider2D>();
            body.gravityScale = gravityScale;
        }

        private void FixedUpdate()
        {
            if (!IsFlying)
            {
                return;
            }

            if (worldBounds != null && !worldBounds.Contains(ImpactReferencePosition))
            {
                outsideBoundsDuration += Time.fixedDeltaTime;
                if (outsideBoundsDuration >= worldBounds.ExitDelay)
                {
                    ResolveMiss();
                    return;
                }
            }
            else
            {
                outsideBoundsDuration = 0f;
            }

            Vector2 velocity = body.linearVelocity;
            float minimumSpeedSquared = minimumSpeedToRotate * minimumSpeedToRotate;
            if (velocity.sqrMagnitude >= minimumSpeedSquared)
            {
                lowSpeedDuration = 0f;
                float angle = Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg;
                body.SetRotation(angle + spriteAngleOffset);
                return;
            }

            // At very low speed the last meaningful orientation is preserved.
            if (lowSpeedStopDelay > 0f)
            {
                lowSpeedDuration += Time.fixedDeltaTime;
                if (lowSpeedDuration >= lowSpeedStopDelay)
                {
                    ResolveMiss();
                }
            }
        }

        public void Launch(Vector2 impulse)
        {
            transform.SetParent(null);
            gameObject.SetActive(true);
            IsStuck = false;
            IsFlying = true;
            lowSpeedDuration = 0f;
            outsideBoundsDuration = 0f;
            impactHandled = false;
            arrowCollider.enabled = true;
            body.simulated = true;
            body.bodyType = RigidbodyType2D.Dynamic;
            body.gravityScale = gravityScale;
            body.linearVelocity = Vector2.zero;
            body.angularVelocity = 0f;
            body.AddForce(impulse, ForceMode2D.Impulse);
        }

        public void Configure(GameManager manager, WorldBounds bounds)
        {
            gameManager = manager;
            worldBounds = bounds;
        }

        /// <summary>Stops the shot without attaching the arrow.</summary>
        public void StopFlight()
        {
            if (!IsFlying)
            {
                return;
            }

            IsFlying = false;
            FlightEnded?.Invoke(this);
        }

        /// <summary>Simple extension point for a target to attach the arrow later.</summary>
        public void StickTo(Transform parent, Vector2 worldPosition, float worldAngle)
        {
            if (parent == null)
            {
                return;
            }

            body.linearVelocity = Vector2.zero;
            body.angularVelocity = 0f;
            body.simulated = false;
            arrowCollider.enabled = false;
            transform.SetPositionAndRotation(worldPosition, Quaternion.Euler(0f, 0f, worldAngle));
            transform.SetParent(parent, true);
            IsStuck = true;
            StopFlight();
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (IsFlying && !impactHandled)
            {
                Hit?.Invoke(this, collision.collider);
                HandleImpact(collision.collider, collision.GetContact(0).point);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (IsFlying && !impactHandled)
            {
                Hit?.Invoke(this, other);
                HandleImpact(other, other.ClosestPoint(ImpactReferencePosition));
            }
        }

        private Vector2 ImpactReferencePosition => arrowTip != null ? arrowTip.position : transform.position;

        private void HandleImpact(Collider2D hitCollider, Vector2 impactPoint)
        {
            IArrowImpactReceiver receiver = hitCollider.GetComponentInParent<IArrowImpactReceiver>();
            if (receiver == null || !receiver.TryRegisterImpact(this))
            {
                return;
            }

            impactHandled = true;
            Vector2 tipOffset = ImpactReferencePosition - (Vector2)transform.position;
            StickTo(receiver.AttachmentTransform, impactPoint - tipOffset, transform.eulerAngles.z);

            if (receiver.Result == ArrowImpactResult.Victory)
            {
                gameManager?.Win();
            }
            else
            {
                gameManager?.Lose();
            }
        }

        private void ResolveMiss()
        {
            if (impactHandled)
            {
                return;
            }

            impactHandled = true;
            body.linearVelocity = Vector2.zero;
            body.angularVelocity = 0f;
            body.simulated = false;
            arrowCollider.enabled = false;
            StopFlight();
            gameManager?.Lose();
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (body == null)
            {
                body = GetComponent<Rigidbody2D>();
            }

            if (body != null)
            {
                body.gravityScale = gravityScale;
            }
        }
#endif
    }
}
