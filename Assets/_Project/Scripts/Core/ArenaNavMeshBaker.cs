using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace CombatPrototype.Core
{
    [DefaultExecutionOrder(-1000)]
    public class ArenaNavMeshBaker : MonoBehaviour
    {
        [SerializeField] private Vector3 boundsSize = new Vector3(80f, 20f, 80f);
        [SerializeField] private LayerMask includedLayers = ~0;
        [SerializeField] private int agentTypeId;

        private NavMeshDataInstance navMeshInstance;

        private void Awake()
        {
            Bake();
        }

        private void OnDestroy()
        {
            navMeshInstance.Remove();
        }

        public void Bake()
        {
            navMeshInstance.Remove();

            var sources = new List<NavMeshBuildSource>();
            NavMeshBuilder.CollectSources(transform, includedLayers, NavMeshCollectGeometry.PhysicsColliders, 0, new List<NavMeshBuildMarkup>(), sources);

            NavMeshBuildSettings settings = NavMesh.GetSettingsByID(agentTypeId);
            var bounds = new Bounds(transform.position, boundsSize);
            NavMeshData data = NavMeshBuilder.BuildNavMeshData(settings, sources, bounds, Vector3.zero, Quaternion.identity);
            navMeshInstance = NavMesh.AddNavMeshData(data);
        }
    }
}
