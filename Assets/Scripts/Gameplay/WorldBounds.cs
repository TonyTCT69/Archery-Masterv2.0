using UnityEngine;

namespace ArcheryMaster.Gameplay
{
    [DisallowMultipleComponent]
    public sealed class WorldBounds : MonoBehaviour
    {
        [SerializeField] private Vector2 center;
        [SerializeField] private Vector2 size = new Vector2(30f, 20f);
        [SerializeField, Min(0f)] private float exitDelay = 0.25f;

        public float ExitDelay => exitDelay;

        public bool Contains(Vector2 worldPosition)
        {
            Vector2 halfSize = size * 0.5f;
            Vector2 worldCenter = (Vector2)transform.position + center;
            return worldPosition.x >= worldCenter.x - halfSize.x && worldPosition.x <= worldCenter.x + halfSize.x &&
                   worldPosition.y >= worldCenter.y - halfSize.y && worldPosition.y <= worldCenter.y + halfSize.y;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            size.x = Mathf.Max(0.01f, size.x);
            size.y = Mathf.Max(0.01f, size.y);
            exitDelay = Mathf.Max(0f, exitDelay);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube((Vector2)transform.position + center, size);
        }
#endif
    }
}
