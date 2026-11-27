using System;
using System.Collections.Generic;
using System.ComponentModel.Design;
using UnityEngine;

namespace Bipolar.ProceduralMeshes
{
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
                isDetached = value;
                if (isDetached)
                    Detach();
                else
                    Attach();
            }
        }

        private void Reset()
        {
            GetComponentsInChildren(meshFilters);
            GetComponentsInChildren(meshColliders);
        }

        private void Awake()
        {
            isDetached = startDetached;
        }

        private void OnEnable()
        {

        }

        [ContextMenu("Refresh Mesh")]
        private void Refresh() => Refresh(source);

        private void Refresh(ProceduralMesh mesh)
        {
            if (this == null && source)
            {
                source.OnChanged -= Refresh;
                return;
            }
      
            if (enabled && source)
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
            Refresh();
        }
    }
}
