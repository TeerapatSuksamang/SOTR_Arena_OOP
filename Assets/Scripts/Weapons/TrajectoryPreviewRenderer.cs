using UnityEngine;

namespace SOTR
{
    [RequireComponent(typeof(LineRenderer))]
    public sealed class TrajectoryPreviewRenderer : MonoBehaviour
    {
        private const int Segments = 240;
        private readonly Vector3[] points = new Vector3[Segments + 1];
        private LineRenderer line;
        private Transform ring;
        private Mesh ringMesh;

        private void Awake()
        {
            line = GetComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.startWidth = 0.035f;
            line.endWidth = 0.024f;
            line.sharedMaterial = WeaponVisuals.SharedMaterial;
            line.generateLightingData = true;
            var marker = new GameObject("Predicted impact", typeof(MeshFilter), typeof(MeshRenderer));
            ring = marker.transform;
            ring.SetParent(transform, false);
            ringMesh = MakeRing();
            marker.GetComponent<MeshFilter>().sharedMesh = ringMesh;
            marker.GetComponent<MeshRenderer>().sharedMaterial = WeaponVisuals.SharedMaterial;
            Hide();
        }

        public void Show(BallisticPath path, Transform owner)
        {
            points[0] = path.Start;
            int count = 1;
            ring.gameObject.SetActive(false);
            for (int i = 1; i <= Segments; i++)
            {
                Vector3 next = path.Position(i * BallisticPath.SampleTime);
                if (path.FirstImpact(points[count - 1], next, owner, out RaycastHit hit))
                {
                    points[count++] = hit.point;
                    ring.SetPositionAndRotation(hit.point + hit.normal * 0.015f,
                        Quaternion.FromToRotation(Vector3.up, hit.normal));
                    ring.gameObject.SetActive(true);
                    break;
                }
                points[count++] = next;
            }
            line.enabled = true;
            line.positionCount = count;
            line.SetPositions(points);
        }

        public void Hide()
        {
            if (line != null) line.enabled = false;
            if (ring != null) ring.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (ringMesh != null) Destroy(ringMesh);
        }

        private static Mesh MakeRing()
        {
            const int sides = 40;
            var vertices = new Vector3[2 * sides];
            var triangles = new int[6 * sides];
            for (int i = 0; i < sides; i++)
            {
                float angle = 2f * Mathf.PI * i / sides;
                Vector3 ray = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                int inner = 2 * i, next = 2 * ((i + 1) % sides);
                vertices[inner] = ray * 0.20f;
                vertices[inner + 1] = ray * 0.27f;
                int tri = 6 * i;
                triangles[tri] = inner;
                triangles[tri + 1] = next;
                triangles[tri + 2] = inner + 1;
                triangles[tri + 3] = inner + 1;
                triangles[tri + 4] = next;
                triangles[tri + 5] = next + 1;
            }
            var mesh = new Mesh { name = "Impact ring", vertices = vertices, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
