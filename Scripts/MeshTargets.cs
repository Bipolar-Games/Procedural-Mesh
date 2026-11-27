using System;
using System.Collections.Generic;
using UnityEngine;

namespace Bipolar.ProceduralMeshes
{
    /// <summary>
    /// Supplies a mesh to a group of components and remembers which of them got it, so it can be taken back
    /// from the ones that leave the group.
    /// </summary>
    internal sealed class MeshTargets<T> where T : Component
    {
        private readonly Func<T, Mesh> getMesh;
        private readonly Action<T, Mesh> setMesh;

        private readonly List<T> suppliedTargets = new List<T>();
        private Mesh suppliedMesh;
        private int suppliedVersion;

        public MeshTargets(Func<T, Mesh> getMesh, Action<T, Mesh> setMesh)
        {
            this.getMesh = getMesh;
            this.setMesh = setMesh;
        }

        /// <summary>Assigns only where something changed, so it is cheap to call every frame.</summary>
        public void Supply(IList<T> targets, Mesh mesh, int version)
        {
            if (mesh == null)
            {
                Clear();
                return;
            }

            for (int i = suppliedTargets.Count - 1; i >= 0; i--)
            {
                var suppliedTarget = suppliedTargets[i];
                if (targets.Contains(suppliedTarget))
                    continue;

                TakeBack(suppliedTarget);
                suppliedTargets.RemoveAt(i);
            }

            bool isGeometryChanged = mesh != suppliedMesh || version != suppliedVersion;
            suppliedMesh = mesh;
            suppliedVersion = version;

            for (int i = 0; i < targets.Count; i++)
            {
                var target = targets[i];
                if (target == null)
                    continue;

                if (isGeometryChanged || getMesh.Invoke(target) != mesh)
                    setMesh.Invoke(target, mesh);

                if (suppliedTargets.Contains(target) == false)
                    suppliedTargets.Add(target);
            }
        }

        public void Clear()
        {
            for (int i = 0; i < suppliedTargets.Count; i++)
                TakeBack(suppliedTargets[i]);

            suppliedTargets.Clear();
            suppliedMesh = null;
        }

        private void TakeBack(T target)
        {
            // A mesh assigned by someone else stays untouched
            if (target && getMesh.Invoke(target) == suppliedMesh)
                setMesh.Invoke(target, null);
        }
    }
}
