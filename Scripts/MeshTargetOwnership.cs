using System.Collections.Generic;
using UnityEngine;

namespace Bipolar.ProceduralMeshes
{
    /// <summary>Makes sure that only one controller at a time supplies a mesh to a component.</summary>
    internal static class MeshTargetOwnership
    {
        private static readonly Dictionary<Component, ProceduralMeshController> owners = new Dictionary<Component, ProceduralMeshController>();

        public static bool TryClaim(Component target, ProceduralMeshController claimant, out ProceduralMeshController owner)
        {
            // An owner that no longer lists the target just hasn't synchronized yet, so it can be taken over
            if (owners.TryGetValue(target, out owner) && owner != claimant && owner && owner.HasTarget(target))
                return false;

            owners[target] = claimant;
            owner = claimant;
            return true;
        }

        /// <returns>False if the target has been taken over by another controller.</returns>
        public static bool Release(Component target, ProceduralMeshController claimant)
        {
            if (owners.TryGetValue(target, out var owner) == false || owner != claimant)
                return false;

            owners.Remove(target);
            return true;
        }
    }
}
