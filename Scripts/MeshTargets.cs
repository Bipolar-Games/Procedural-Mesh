using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Bipolar.ProceduralMeshes
{
    /// <summary>
    /// A set of components that get a mesh from a controller. Remembers which of them got it, so it can be taken back
    /// from the ones that leave the set.
    /// </summary>
    /// <remarks>
    /// The Inspector and Undo modify the serialized list directly, bypassing <see cref="Add"/> and <see cref="Remove"/>,
    /// so <see cref="Supply"/> has to look for changes anyway.
    /// </remarks>
    internal abstract class MeshTargets<T> : ICollection<T>
        where T : Component
    {
        [SerializeField]
        private List<T> targets = new List<T>();

        private readonly List<T> suppliedTargets = new List<T>();
        private readonly HashSet<T> conflictingTargets = new HashSet<T>();

        [NonSerialized]
        private ProceduralMeshController owner;
        [NonSerialized]
        private Mesh suppliedMesh;
        [NonSerialized]
        private int suppliedVersion;

        public int Count => targets.Count;

        bool ICollection<T>.IsReadOnly => false;

        public void Add(T item)
        {
            if (item == null || targets.Contains(item))
                return;

            targets.Add(item);
            if (suppliedMesh)
                SupplyTarget(item, false);
        }

        public bool Remove(T item)
        {
            // The Inspector allows duplicates, so all occurrences are removed
            if (targets.RemoveAll(target => target == item) == 0)
                return false;

            StopSupplying(item);
            return true;
        }

        public void Clear()
        {
            StopSupplyingAll();
            targets.Clear();
        }

        public bool Contains(T item) => targets.Contains(item);

        public void CopyTo(T[] array, int arrayIndex) => targets.CopyTo(array, arrayIndex);

        public List<T>.Enumerator GetEnumerator() => targets.GetEnumerator();

        IEnumerator<T> IEnumerable<T>.GetEnumerator() => GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        /// <summary>Assigns only where something changed, so it is cheap to call every frame.</summary>
        public void Supply(ProceduralMeshController controller, Mesh mesh, int version)
        {
            owner = controller;
            if (mesh == null)
            {
                Withdraw();
                return;
            }

            for (int i = suppliedTargets.Count - 1; i >= 0; i--)
                if (targets.Contains(suppliedTargets[i]) == false)
                    StopSupplying(suppliedTargets[i]);

            conflictingTargets.RemoveWhere(target => targets.Contains(target) == false);

            bool isGeometryChanged = mesh != suppliedMesh || version != suppliedVersion;
            suppliedMesh = mesh;
            suppliedVersion = version;

            for (int i = 0; i < targets.Count; i++)
                if (targets[i])
                    SupplyTarget(targets[i], isGeometryChanged);
        }

        /// <summary>Takes the mesh back from all targets, but keeps them in the set.</summary>
        public void Withdraw()
        {
            StopSupplyingAll();
            suppliedMesh = null;
        }

        protected abstract Mesh GetMesh(T target);

        protected abstract void SetMesh(T target, Mesh mesh);

        private void SupplyTarget(T target, bool isGeometryChanged)
        {
            if (MeshTargetOwnership.TryClaim(target, owner, out var currentOwner) == false)
            {
                suppliedTargets.Remove(target);
                // Logged once, until the conflict is gone
                if (conflictingTargets.Add(target))
                    Debug.LogError($"ProceduralMeshController: {typeof(T).Name} on '{target.name}' is already used by the controller on '{currentOwner.name}'.", owner);

                return;
            }

            conflictingTargets.Remove(target);
            if (isGeometryChanged || GetMesh(target) != suppliedMesh)
                SetMesh(target, suppliedMesh);

            if (suppliedTargets.Contains(target) == false)
                suppliedTargets.Add(target);
        }

        private void StopSupplying(T target)
        {
            conflictingTargets.Remove(target);
            if (suppliedTargets.Remove(target))
                TakeBack(target);
        }

        private void StopSupplyingAll()
        {
            for (int i = 0; i < suppliedTargets.Count; i++)
                TakeBack(suppliedTargets[i]);

            suppliedTargets.Clear();
            conflictingTargets.Clear();
        }

        private void TakeBack(T target)
        {
            // A target taken over by another controller, or given a mesh by someone else, stays untouched
            bool wasOwned = MeshTargetOwnership.Release(target, owner);
            if (wasOwned && target && GetMesh(target) == suppliedMesh)
                SetMesh(target, null);
        }
    }

    [Serializable]
    internal sealed class MeshFilterTargets : MeshTargets<MeshFilter>
    {
        protected override Mesh GetMesh(MeshFilter target) => target.sharedMesh;

        protected override void SetMesh(MeshFilter target, Mesh mesh) => target.sharedMesh = mesh;
    }

    [Serializable]
    internal sealed class MeshColliderTargets : MeshTargets<MeshCollider>
    {
        protected override Mesh GetMesh(MeshCollider target) => target.sharedMesh;

        protected override void SetMesh(MeshCollider target, Mesh mesh)
        {
            // A collider doesn't notice that the geometry of its mesh changed, unless the mesh is assigned again
            target.sharedMesh = null;
            target.sharedMesh = mesh;
        }
    }
}
