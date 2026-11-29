using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

public static class ValidateNav
{
    public static string Check()
    {
        var surface = Object.FindAnyObjectByType<NavMeshSurface>();
        if (surface == null) return "FAIL: No NavMeshSurface";
        if (surface.navMeshData == null) return "FAIL: navMeshData is null";

        var playerGo = GameObject.Find("Player");
        if (playerGo == null) return "FAIL: No Player GameObject";
        var hasHealth = playerGo.GetComponent<PlayerHealth>() != null;

        var agents = Object.FindObjectsByType<NavMeshAgent>();
        int completePaths = 0;
        int onNavMesh = 0;
        int matchingType = 0;
        int validRb = 0;

        Vector3 targetPos = playerGo.transform.position;
        if (NavMesh.SamplePosition(targetPos, out NavMeshHit navHit, 5f, NavMesh.AllAreas))
        {
            targetPos = navHit.position;
        }

        for (int i = 0; i < agents.Length; i++)
        {
            var agent = agents[i];
            if (agent.agentTypeID == surface.agentTypeID) matchingType++;
            if (agent.isOnNavMesh) onNavMesh++;

            var rb = agent.GetComponent<Rigidbody>();
            if (rb == null || rb.isKinematic) validRb++;

            var path = new NavMeshPath();
            if (agent.isOnNavMesh && agent.CalculatePath(targetPos, path) && path.status == NavMeshPathStatus.PathComplete)
            {
                completePaths++;
            }
        }

        return $"OK: surfaceData=true, playerHasHealth={hasHealth}, playerPos={playerGo.transform.position}, navPos={targetPos}, agents={agents.Length}, matchingType={matchingType}, onNavMesh={onNavMesh}, completePaths={completePaths}, validRb={validRb}";
    }
}
