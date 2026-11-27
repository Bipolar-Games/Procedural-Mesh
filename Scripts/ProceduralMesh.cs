using UnityEngine;

namespace Bipolar.ProceduralMeshes
{
    public abstract class ProceduralMesh : ScriptableObject
    {
        public event System.Action<ProceduralMesh> OnChanged;
        
        public int Version { get; private set; }

        public abstract void BuildMesh(Mesh mesh);

        public virtual void Validate() { }

        public Mesh GetSharedMesh()
        {
            RebuildSharedMesh();
            return sharedMesh;
        }

        protected virtual void OnValidate()
        {
            Validate();
            MarkDirty();
            RebuildSharedMesh();
            OnChanged?.Invoke(this);
        }

        protected void MarkDirty() => Version++;

        private void RebuildSharedMesh()
        {
            if (sharedMesh == null)
            {
                sharedMesh = new Mesh
                {
                    hideFlags = HideFlags.HideAndDontSave
                };
            }
            sharedMesh.Clear();
            BuildMesh(sharedMesh);
        }

        private Mesh sharedMesh;
    }
}
