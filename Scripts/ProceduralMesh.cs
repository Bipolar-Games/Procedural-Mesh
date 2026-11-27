using System.Collections.Generic;
using UnityEngine;

namespace Bipolar.ProceduralMeshes
{
    public abstract class ProceduralMesh : ScriptableObject
    {
        public event System.Action<ProceduralMesh> OnChanged;

        public int Version { get; private set; }

        public abstract void BuildMesh(Mesh mesh);

        public virtual void Validate() { }

        public Mesh SharedMesh
        {
            get
            {
                RebuildSharedMesh();
                return sharedMesh;
            }
        }

        protected virtual void OnValidate()
        {
            Validate();
            MarkDirty();
            RebuildSharedMesh();
            OnChanged?.Invoke(this);
        }

        protected void MarkDirty()
        {
            Version++;
#if UNITY_EDITOR
            if (Application.isPlaying == false)
                UnityEditor.EditorApplication.QueuePlayerLoopUpdate();
#endif
        }

        protected void SetValue<T>(ref T field, T value)
        {
            if (EqualityComparer<T>.Default.Equals(field, value))
                return;

            field = value;
            Validate();
            MarkDirty();
        }

        private void RebuildSharedMesh()
        {
            if (sharedMesh && builtVersion == Version)
                return;

            if (sharedMesh == null)
            {
                sharedMesh = new Mesh
                {
                    name = $"{name} (Shared)",
                    hideFlags = HideFlags.HideAndDontSave
                };
            }

            builtVersion = Version;
            sharedMesh.Clear();
            BuildMesh(sharedMesh);
        }

        // Not serialized, so that a script reload forces a rebuild with the new BuildMesh code
        [System.NonSerialized]
        private Mesh sharedMesh;
        [System.NonSerialized]
        private int builtVersion;
    }
}
