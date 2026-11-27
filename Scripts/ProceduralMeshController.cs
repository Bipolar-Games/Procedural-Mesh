using System.Collections.Generic;
using UnityEngine;
using UnityPipeline.Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Bipolar.ProceduralMeshes
{
    [ExecuteAlways]
    [AddComponentMenu("Bipolar/Procedural Mesh Controller")]
    public sealed class ProceduralMeshController : MonoBehaviour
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

        [SerializeField]
        private List<MeshFilter> meshFilters = new List<MeshFilter>();
        public IList<MeshFilter> MeshFilters => meshFilters;

        [SerializeField]
        private List<MeshCollider> meshColliders = new List<MeshCollider>();
        public IList<MeshCollider> MeshColliders => meshColliders;

        [SerializeField]
        private bool startDetached;

        [Header("States")]
        [SerializeField]
        private bool isDetached;
        public bool IsDetached
        {
            get => isDetached;
            set
            {
                if (value && isDetached == false)
                    Detach();
                else if (isDetached && value == false)
                    Attach();
                isDetached = value;
            }
        }

        private void Reset()
        {
            GetComponentsInChildren(meshColliders);
            GetComponentsInChildren(meshFilters);
        }

        private void Awake()
        {
            isDetached = startDetached;
        }

        private void OnEnable()
        {
            RefreshMesh();
        }

        [ContextMenu("Refresh Mesh")]
        public void Refresh()
        {
            if (source == null)
            {
                Debug.LogError("ProceduralMeshController: No source mesh assigned.", this);
                return;
            }
            RefreshMesh();
        }

        private void RefreshMesh()
        {
            if (source == null)
                return;

            if (IsDetached)
            {
            }
            else
            {
                var sharedMesh = source.GetSharedMesh();
                foreach (var meshFilter in meshFilters)
                    meshFilter.sharedMesh = sharedMesh;

                foreach (var meshCollider in meshColliders)
                {
                    meshCollider.sharedMesh = null;
                    meshCollider.sharedMesh = sharedMesh;
                }

            }




            if (enabled)
            {
                //source.BuildMesh(Mesh);
                // Mesh.name = source.name + " Generated";

                foreach (var meshFilter in meshFilters) ;
                // meshFilter.sharedMesh = Mesh;
                OnMeshChanged?.Invoke(this);
            }
        }


        private void Detach()
        {

        }

        private void Attach()
        {

        }






        private void OnValidate()
        {
            RefreshMesh();
        }
    }
}
