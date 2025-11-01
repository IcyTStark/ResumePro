using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace Nukebox.Games.DistanceMonitor
{
    public class OptimizedDistanceMonitor :  MonoBehaviour
    {
        #region Variables
        [Header("Performance Settings")]
        [SerializeField] private float checkInterval = 0.2f; // Check every 200ms instead of every frame
        [SerializeField] private float proximityThreshold = 0.5f;

        // Static manager to handle all agents efficiently
        private static readonly Dictionary<NavMeshAgent, System.Action> s_monitoredAgents = new();
        private static Coroutine s_globalMonitorCoroutine;
        #endregion

        #region Methods
        public static void StartMonitoring(NavMeshAgent agent, System.Action onReachCallback)
        {
            if (agent == null || onReachCallback == null) return;

            // Add to monitored agents
            s_monitoredAgents[agent] = onReachCallback;

            // Start global monitor if not running
            if (s_globalMonitorCoroutine == null && s_monitoredAgents.Count > 0)
            {
                var monitorComponent = FindFirstObjectByType<OptimizedDistanceMonitor>();
                if (monitorComponent != null)
                {
                    s_globalMonitorCoroutine = monitorComponent.StartCoroutine(GlobalMonitorCoroutine());
                }
            }
        }

        public static void StopMonitoring(NavMeshAgent agent)
        {
            s_monitoredAgents.Remove(agent);

            // Stop global monitor if no agents
            if (s_monitoredAgents.Count == 0 && s_globalMonitorCoroutine != null)
            {
                var monitorComponent = FindFirstObjectByType<OptimizedDistanceMonitor>();
                if (monitorComponent != null)
                {
                    monitorComponent.StopCoroutine(s_globalMonitorCoroutine);
                    s_globalMonitorCoroutine = null;
                }
            }
        }

        private static IEnumerator GlobalMonitorCoroutine()
        {
            var waitInterval = new WaitForSeconds(0.2f); // Pre-cached wait instruction

            while (s_monitoredAgents.Count > 0)
            {

                var agentSnapshot = s_monitoredAgents.ToArray(); // Creates a safe array copy to iterate over
                // Check all agents in batches to spread CPU load
              //  var agentsToRemove = new List<NavMeshAgent>();

                foreach (var kvp in agentSnapshot)
                {
                    var agent = kvp.Key;
                    var callback = kvp.Value;

                    // Skip if agent was removed from original dictionary while we were processing
                    if (!s_monitoredAgents.ContainsKey(agent))
                        continue;

                    // Skip invalid agents
                    if (agent == null || !agent.isActiveAndEnabled || !agent.isOnNavMesh)
                    {
                        //agentsToRemove.Add(agent);
                        continue;
                    }

                    // Check if reached destination
                    if (!agent.pathPending && agent.remainingDistance < 0.5f)
                    {
                      //  agentsToRemove.Add(agent);
                        callback?.Invoke();
                    }
                }

                // Remove completed agents
                //foreach (var agent in agentsToRemove)
                //{
                //    s_monitoredAgents.Remove(agent);
                //}

                yield return waitInterval; // Wait 200ms before next check
            }

            s_globalMonitorCoroutine = null;
        }
        #endregion
    }
}
