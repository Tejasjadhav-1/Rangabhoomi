using UnityEngine;

namespace Rangabhoomi.Enemy
{
    /// <summary>
    /// Draws a small Scene View marker for patrol waypoints (editor-only, invisible in builds).
    /// </summary>
    public class PatrolPointGizmo : MonoBehaviour
    {
        [SerializeField] private Color markerColor = new Color(0.25f, 0.9f, 0.55f, 0.9f);
        [SerializeField] private float radius = 0.45f;
        [SerializeField] private float pinHeight = 1.5f;

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            Vector3 basePos = transform.position;
            Vector3 topPos = basePos + Vector3.up * pinHeight;

            Gizmos.color = markerColor;
            Gizmos.DrawLine(basePos, topPos);
            Gizmos.DrawSphere(topPos, radius * 0.45f);
            Gizmos.DrawWireSphere(basePos + Vector3.up * 0.05f, radius);

            UnityEditor.Handles.color = markerColor;
            UnityEditor.Handles.Label(topPos + Vector3.up * 0.25f, gameObject.name);
        }
#endif
    }
}
