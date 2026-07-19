using UnityEngine;
using UnityEngine.Events;

namespace ArcheryMaster.Gameplay
{
    [DisallowMultipleComponent, RequireComponent(typeof(Collider2D))]
    public sealed class Target : MonoBehaviour, IArrowImpactReceiver
    {
        [SerializeField] private Transform attachmentTransform;
        [SerializeField] private UnityEvent onArrowImpact;
        private bool validated;

        public ArrowImpactResult Result => ArrowImpactResult.Victory;
        public Transform AttachmentTransform => attachmentTransform != null ? attachmentTransform : transform;

        public bool TryRegisterImpact(ArrowProjectile arrow)
        {
            if (validated || arrow == null) return false;
            validated = true;
            onArrowImpact?.Invoke();
            return true;
        }
    }
}
