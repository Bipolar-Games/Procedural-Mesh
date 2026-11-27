using UnityEngine;

namespace Bipolar.ProceduralMeshes.Examples
{
    [CreateAssetMenu(menuName = CreateAssetMenuPath.Root + "Cone Procedural Mesh")]
    public class ProceduralCone : ProceduralMesh
    {
        [SerializeField]
        [Min(3)]
        private int resolution = 8;
        public int Resolution
        {
            get => resolution;
            set => SetValue(ref resolution, value);
        }

        [SerializeField]
        [Min(0)]
        private float radius1 = 0;
        public float Radius1
        {
            get => radius1;
            set => SetValue(ref radius1, value);
        }

        [SerializeField]
        [Min(0)]
        private float radius2 = 1;
        public float Radius2
        {
            get => radius2;
            set => SetValue(ref radius2, value);
        }

        [SerializeField]
        [Min(0)]
        private float depth = 2;
        public float Depth
        {
            get => depth;
            set => SetValue(ref depth, value);
        }

        [SerializeField]
        [Range(0, 1)]
        private float pivotRelativeHeight = 0;
        public float PivotRelativeHeight
        {
            get => pivotRelativeHeight;
            set => SetValue(ref pivotRelativeHeight, value);
        }

        public override void Validate()
        {
            resolution = Mathf.Max(resolution, 3);
            radius1 = Mathf.Max(radius1, 0);
            radius2 = Mathf.Max(radius2, 0);
            depth = Mathf.Max(depth, 0);
            pivotRelativeHeight = Mathf.Clamp01(pivotRelativeHeight);
        }

        public override void BuildMesh(Mesh mesh)
        {
            var vertices = new Vector3[2 * Resolution];
            var uvs = new Vector2[2 * Resolution];

            int triCount = 2 * 3 * Resolution;
            var triangles = new int[triCount];
            int currentTriangleIndex = 0;

            Vector3 topPosition = (1f - PivotRelativeHeight) * Depth * Vector3.up;
            Vector3 bottomPosition = PivotRelativeHeight * Depth * Vector3.down;
            float angleDelta = 360f / Resolution;
            for (int i = 0; i < Resolution; i++)
            {
                float angle = angleDelta * i;
                var radialDirection = Quaternion.AngleAxis(angle, Vector3.up) * Vector3.forward;
                vertices[i] = topPosition + radialDirection * Radius1;
                vertices[Resolution + i] = bottomPosition + radialDirection * Radius2;

                int nextIndex = (i + 1) % Resolution;
                AddQuad(Resolution + i, Resolution + nextIndex, i, nextIndex);
            }

            void AddTriangle(int a, int b, int c)
            {
                triangles[currentTriangleIndex++] = a;
                triangles[currentTriangleIndex++] = b;
                triangles[currentTriangleIndex++] = c;
            }

            void AddQuad(int a, int b, int c, int d)
            {
                AddTriangle(a, b, c);
                AddTriangle(c, b, d);
            }

            mesh.Clear();
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.uv = uvs;
            mesh.RecalculateNormals();
        }
    }
}