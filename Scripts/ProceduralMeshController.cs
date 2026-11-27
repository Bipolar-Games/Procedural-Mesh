using System.Collections.Generic;
using UnityEngine;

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
                bool canDetach = Application.IsPlaying(this);
                if (value && canDetach == false)
                    Debug.LogWarning("ProceduralMeshController: Detach works only in Play Mode. Use Start Detached instead.", this);

                isDetached = value && canDetach;
                if (isDetached && detachedMesh == null)
                    Detach();
                else if (detachedMesh && isDetached == false)
                    Attach();
            }
        }

        private Mesh detachedMesh;
        
        public Mesh CurrentMesh => IsDetached
            ? detachedMesh
            : source != null ? source.SharedMesh : null;

        private void Reset()
        {
            GetComponentsInChildren(meshColliders);
            GetComponentsInChildren(meshFilters);
        }

        private void Awake()
        {
            IsDetached = startDetached && Application.IsPlaying(this);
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
            var currentMesh = CurrentMesh;
            if (currentMesh == null)
                return;

            foreach (var meshFilter in meshFilters)
                if (meshFilter)
                    meshFilter.sharedMesh = currentMesh;

            foreach (var meshCollider in meshColliders)
            {
                if (meshCollider)
                {
                    meshCollider.sharedMesh = null;
                    meshCollider.sharedMesh = currentMesh;
                }
            }



            // DO USUNIĘCIA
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
            if (source == null)
            {
                Debug.LogWarning("ProceduralMeshController: Cannot detach without a source mesh.", this);
                isDetached = false;
                return;
            }

            var sharedMesh = source.SharedMesh;
            detachedMesh = Instantiate(sharedMesh);
            detachedMesh.name = $"{source.name} (Detached)";
            // Instantiate copies hideFlags, so they are set explicitly. The mesh is destroyed by this component
            detachedMesh.hideFlags = HideFlags.HideAndDontSave;
            RefreshMesh();
        }

        private void Attach()
        {
            DestroyDetachedMesh();
            RefreshMesh();
        }

        private void DestroyDetachedMesh()
        {
            if (detachedMesh)
                Destroy(detachedMesh);

            detachedMesh = null;
        }

        private void OnDestroy()
        {
            DestroyDetachedMesh();
        }

        private void OnValidate()
        {
            IsDetached = IsDetached;
            RefreshMesh();
        }
    }
}
