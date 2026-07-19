using UnityEngine;

namespace ArcheryMaster.Gameplay
{
    /// <summary>Displays a ballistic path using the current 2D gravity.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(LineRenderer))]
    public sealed class TrajectoryPreview : MonoBehaviour
    {
        [Header("Trajectory")]
        [SerializeField, Min(2)] private int pointCount = 24;
        [SerializeField, Min(0.01f)] private float timeBetweenPoints = 0.08f;

        private LineRenderer lineRenderer;

        private void Awake()
        {
            lineRenderer = GetComponent<LineRenderer>();
            lineRenderer.useWorldSpace = true;
            Hide();
        }

        /// <summary>Recalculates and displays the preview without temporary arrays.</summary>
        public void Show(Vector2 startPosition, Vector2 initialVelocity, float gravityScale)
        {
            if (lineRenderer == null)
            {
                lineRenderer = GetComponent<LineRenderer>();
            }

            lineRenderer.enabled = true;
            lineRenderer.positionCount = pointCount;
            Vector2 gravity = Physics2D.gravity * gravityScale;

            for (int i = 0; i < pointCount; i++)
            {
                float time = i * timeBetweenPoints;
                Vector2 position = startPosition + initialVelocity * time + 0.5f * gravity * time * time;
                lineRenderer.SetPosition(i, new Vector3(position.x, position.y, transform.position.z));
            }
        }

        public void Hide()
        {
            if (lineRenderer != null)
            {
                lineRenderer.enabled = false;
                lineRenderer.positionCount = 0;
            }
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            pointCount = Mathf.Max(2, pointCount);
            timeBetweenPoints = Mathf.Max(0.01f, timeBetweenPoints);
        }
#endif
    }
}
