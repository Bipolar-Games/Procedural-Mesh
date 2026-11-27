using System.Collections.Generic;
using UnityEngine;

namespace Bipolar.ProceduralMeshes
{
    [AddComponentMenu("Bipolar/Procedural Mesh Controller")]
    public class ProceduralMeshController : MonoBehaviour
    {
        public event System.Action<ProceduralMeshController> OnMeshChanged;

        [SerializeField]
        private ProceduralMesh source;
        public ProceduralMesh Source
        {
            get => source;
            set
            {
                bool changed = source != value;
                source = value;
                if (changed)
                    OnMeshChanged?.Invoke(this);
            }
        }

        private MeshFilter _meshFilter;
        public MeshFilter MeshFilter
        {
            get
            {
                if (_meshFilter == null)
                    _meshFilter = GetComponent<MeshFilter>();
                return _meshFilter;
            }
        }

        private Mesh _mesh;
        protected Mesh Mesh
        {
            get
            {
                if (_mesh == null)
                    _mesh = new Mesh();
                return _mesh;
            }
        }

        private void OnEnable()
        {
            Subscribe();
            source.BuildMesh(Mesh);
        }

        [ContextMenu("Refresh Mesh")]
        private void Refresh() => Refresh(source);

#if UNITY_EDITOR
        private ProceduralMesh previousMesh;
#endif

        private void Refresh(ProceduralMesh mesh)
        {
#if UNITY_EDITOR
            if (this == null && source)
            {
                source.OnChanged -= Refresh;
                return;
            }
#endif
            if (enabled && source)
            {
                source.BuildMesh(Mesh);
                Mesh.name = source.name + " Generated";
                MeshFilter.sharedMesh = Mesh;
                OnMeshChanged?.Invoke(this);
            }
        }

        private void OnDisable()
        {
            if (source)
                source.OnChanged -= Refresh;
        }

        private void OnValidate()
        {
#if UNITY_EDITOR
            if (previousMesh)
                previousMesh.OnChanged -= Refresh;
            previousMesh = source;
#endif
            Subscribe();
            Refresh();
        }

        private void Subscribe()
        {
            if (source)
            {
                source.OnChanged -= Refresh;
                source.OnChanged += Refresh;
            }
        }
    }
}
