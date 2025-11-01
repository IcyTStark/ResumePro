using System.Collections;
using NavMeshPlus.Components;
using UnityEngine;
using UnityEngine.AI;

using Utils.Signals;
using Utils.ServiceLocator;

public class LevelManager : MonoBehaviour
{
    [SerializeField] private NavMeshSurface navMeshSurface;

    private ISignalManager signalManager;

    private void Awake()
    {
        signalManager = ServiceLocator.GetService<ISignalManager>();

        navMeshSurface ??= GetComponent<NavMeshSurface>();
    }

    private void OnEnable()
    {
        signalManager.AddListener<BakeNavMeshSignal>(BakeNavmeshSurface);
    }

    private void OnDisable()
    {
        signalManager.RemoveListener<BakeNavMeshSignal>(BakeNavmeshSurface);
    }

    public void BakeNavmeshSurface(BakeNavMeshSignal bakeNavMeshSignal)
    {
        if (navMeshSurface != null)
        {
            StartCoroutine(RebakeAndRepath());
        }
    }

    private IEnumerator RebakeAndRepath()
    {
        if (navMeshSurface != null)
        {
            yield return navMeshSurface.UpdateNavMesh(navMeshSurface.navMeshData);
            RecalculateAllAgents();
        }
    }

    private void RecalculateAllAgents()
    {
        NavMeshAgent[] agents = FindObjectsByType<NavMeshAgent>(FindObjectsSortMode.None);
        foreach (var agent in agents)
        {
            if (agent.isActiveAndEnabled)
            {
                agent.isStopped = true;
                agent.SetDestination(agent.destination);
                agent.isStopped = false;
            }
        }
    }
}
