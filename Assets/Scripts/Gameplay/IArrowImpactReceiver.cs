using UnityEngine;

namespace ArcheryMaster.Gameplay
{
    public enum ArrowImpactResult { Victory, Defeat }

    public interface IArrowImpactReceiver
    {
        ArrowImpactResult Result { get; }
        Transform AttachmentTransform { get; }
        bool TryRegisterImpact(ArrowProjectile arrow);
    }
}
