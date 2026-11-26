using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace CozyGame.Core
{
    /// <summary>
    /// Bakes a NavMesh at runtime from the colliders inside some bounds. Scenes are built in
    /// code, so there is nothing to bake in the editor. The data is removed when the scene unloads.
    /// </summary>
    public sealed class RuntimeNavMesh : MonoBehaviour
    {
        NavMeshDataInstance _instance;

        public static RuntimeNavMesh Build(GameObject owner, Bounds bounds, float agentRadius = 0.3f, float agentHeight = 1.4f)
        {
            var sources = new List<NavMeshBuildSource>();
            NavMeshBuilder.CollectSources(bounds, ~0, NavMeshCollectGeometry.PhysicsColliders, 0,
                new List<NavMeshBuildMarkup>(), sources);

            var settings = NavMesh.GetSettingsByID(0);
            settings.agentRadius = agentRadius;
            settings.agentHeight = agentHeight;
            settings.agentClimb = 0.3f;
            settings.agentSlope = 40f;

            var data = NavMeshBuilder.BuildNavMeshData(settings, sources, bounds, Vector3.zero, Quaternion.identity);
            var comp = owner.AddComponent<RuntimeNavMesh>();
            comp._instance = NavMesh.AddNavMeshData(data);
            return comp;
        }

        void OnDestroy()
        {
            if (_instance.valid) _instance.Remove();
        }

        public static bool Snap(Vector3 point, out Vector3 snapped, float maxDistance = 2f)
        {
            if (NavMesh.SamplePosition(point, out var hit, maxDistance, NavMesh.AllAreas))
            {
                snapped = hit.position;
                return true;
            }
            snapped = point;
            return false;
        }
    }
}
