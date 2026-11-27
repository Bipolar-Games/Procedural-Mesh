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
                source = value;
                Refresh();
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

        private readonly MeshTargets<MeshFilter> filterTargets = new MeshTargets<MeshFilter>(
            meshFilter => meshFilter.sharedMesh,
            (meshFilter, mesh) => meshFilter.sharedMesh = mesh);

        private readonly MeshTargets<MeshCollider> colliderTargets = new MeshTargets<MeshCollider>(
            meshCollider => meshCollider.sharedMesh,
            (meshCollider, mesh) =>
            {
                // A collider doesn't notice that the geometry of its mesh changed, unless the mesh is assigned again
                meshCollider.sharedMesh = null;
                meshCollider.sharedMesh = mesh;
            });

        private bool isSupplying;
        private bool isValidating;

        private Mesh reportedMesh;
        private int reportedVersion;

        private Mesh detachedMesh;

        public Mesh CurrentMesh => IsDetached
            ? detachedMesh
            : source != null ? source.SharedMesh : null;

        private int GeometryVersion => IsDetached || source == null ? 0 : source.Version;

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
            isSupplying = true;
            Refresh();
        }

        /// <summary>Updates all targets immediately instead of waiting for the next update.</summary>
        [ContextMenu("Refresh Mesh")]
        public void Refresh()
        {
            // Meshes are not assigned from OnValidate, the following update does it
            if (isSupplying == false || isValidating)
                return;

            SupplyFilters();
            SupplyColliders();
            NotifyIfMeshChanged();
        }

        private void LateUpdate()
        {
            SupplyFilters();

            // FixedUpdate is not called in edit mode
            if (Application.IsPlaying(this) == false)
                SupplyColliders();

            NotifyIfMeshChanged();
        }

        private void FixedUpdate()
        {
            if (Application.IsPlaying(this))
                SupplyColliders();
        }

        private void SupplyFilters()
        {
            var mesh = CurrentMesh;
            filterTargets.Supply(meshFilters, mesh, GeometryVersion);
        }

        private void SupplyColliders()
        {
            var mesh = CurrentMesh;
            colliderTargets.Supply(meshColliders, mesh, GeometryVersion);
        }

        private void NotifyIfMeshChanged()
        {
            var mesh = CurrentMesh;
            int version = GeometryVersion;
            // ReferenceEquals, because a destroyed mesh would be equal to null
            if (ReferenceEquals(mesh, reportedMesh) && version == reportedVersion)
                return;

            reportedMesh = mesh;
            reportedVersion = version;
            OnMeshChanged?.Invoke(this);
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
            Refresh();
        }

        private void Attach()
        {
            DestroyDetachedMesh();
            Refresh();
        }

        private void DestroyDetachedMesh()
        {
            if (detachedMesh)
                Destroy(detachedMesh);

            detachedMesh = null;
        }

        private void OnDisable()
        {
            isSupplying = false;
            filterTargets.Clear();
            colliderTargets.Clear();
        }

        private void OnDestroy()
        {
            DestroyDetachedMesh();
        }

        private void OnValidate()
        {
            isValidating = true;
            IsDetached = IsDetached;
            isValidating = false;

#if UNITY_EDITOR
            if (Application.isPlaying == false)
                UnityEditor.EditorApplication.QueuePlayerLoopUpdate();
#endif
        }
    }
}
