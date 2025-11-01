using System.Collections;
using System.Collections.Generic;
using UnityEngine;

using UnityEngine.AI;

using Utils.ServiceLocator;
using Utils.Signals;

[RequireComponent(typeof(NavMeshAgent))]
public class DevoteeMovementController : MonoBehaviour
{
    [Header("Component References: ")]
    [SerializeField] private NavMeshAgent navMeshAgent;
    public NavMeshAgent NavMeshAgent => navMeshAgent;

    private ISignalManager signalManager;

    [SerializeField] private Devotee devotee;
    private DevoteeData devoteeData;

    private void Awake()
    {
        navMeshAgent ??= GetComponent<NavMeshAgent>();

        signalManager = ServiceLocator.GetService<ISignalManager>();
    }

    void FlipPlayer()
    {
        if (!navMeshAgent.hasPath || navMeshAgent.velocity.sqrMagnitude < 0.1f)
            return; // Don't change sprites if not moving

        Vector3 direction = navMeshAgent.steeringTarget - transform.position;

        // Convert world coordinates to isometric screen space
        float isoX = direction.x - direction.y; // Isometric X axis (left-right on screen)
        float isoY = (direction.x + direction.y) / 2; // Isometric Y axis (up-down on screen)

        // Determine primary direction in isometric space
        if (Mathf.Abs(isoX) > Mathf.Abs(isoY))
        {
            // Moving primarily along isometric X axis (left-right on screen)
            if (isoX > 0)
            {
                // Moving RIGHT on screen (southeast in world)
                devotee.Character.FrontSpriteObject.SetActive(true);
                devotee.Character.BackSpriteObject.SetActive(false);
                devotee.Character.FrontSprite.flipX = true;
                devotee.ToggleCharacterFlipByDirection(true);
            }
            else
            {
                // Moving LEFT on screen (northwest in world)
                devotee.Character.FrontSpriteObject.SetActive(false);
                devotee.Character.BackSpriteObject.SetActive(true);
                devotee.Character.BackSprite.flipX = true;
                devotee.ToggleCharacterFlipByDirection(false);
            }
        }
        else
        {
            // Moving primarily along isometric Y axis (up-down on screen)
            if (isoY > 0)
            {
                // Moving UP on screen (northeast in world)
                devotee.Character.FrontSpriteObject.SetActive(false);
                devotee.Character.BackSpriteObject.SetActive(true);
                devotee.Character.BackSprite.flipX = false;
                devotee.ToggleCharacterFlipByDirection(true);
            }
            else
            {
                // Moving DOWN on screen (southwest in world)
                devotee.Character.FrontSpriteObject.SetActive(true);
                devotee.Character.BackSpriteObject.SetActive(false);
                devotee.Character.FrontSprite.flipX = false;
                devotee.ToggleCharacterFlipByDirection(true);
            }
        }
    }

    private void Update()
    {
        FlipPlayer();
    }

    private void OnEnable()
    {
        signalManager.AddListener<OnDevoteeInitializedSignal>(SetMovementSpeed);
    }

    private void OnDisable()
    {
        signalManager.RemoveListener<OnDevoteeInitializedSignal>(SetMovementSpeed);
    }

    private void SetMovementSpeed(OnDevoteeInitializedSignal characterSpeedSignal)
    {
        devoteeData = devotee.DevoteeData;

        if (characterSpeedSignal.InstanceID != devoteeData.devoteeID)
            return;

        navMeshAgent.speed = characterSpeedSignal.SpeedValue;
    }

    public void MoveTo(Vector3 inFacilityPosition)
    {
        StartCoroutine(MoveToCoroutine(inFacilityPosition));
    }

    private IEnumerator MoveToCoroutine(Vector3 inFacilityPosition)
    {
        // Wait until NavMeshAgent is properly set up
        while (navMeshAgent == null || !navMeshAgent.enabled || !navMeshAgent.isActiveAndEnabled)
        {
            if (navMeshAgent != null && !navMeshAgent.enabled)
            {
                navMeshAgent.enabled = true;
            }
            yield return null;
        }

        // Additional wait for NavMesh placement if needed
        int attempts = 0;
        while (!navMeshAgent.isOnNavMesh && attempts < 30) // Max 30 frames wait
        {
            if (attempts == 10) // After 10 frames, try to warp to a valid position
            {
                UnityEngine.AI.NavMeshHit hit;
                if (UnityEngine.AI.NavMesh.SamplePosition(transform.position, out hit, 10f, UnityEngine.AI.NavMesh.AllAreas))
                {
                    navMeshAgent.Warp(hit.position);
                }
            }
            attempts++;
            yield return null;
        }

        if (navMeshAgent.isOnNavMesh)
        {
            navMeshAgent.SetDestination(inFacilityPosition);
        }
        else
        {
            Debug.LogError("Failed to place NavMeshAgent on NavMesh after multiple attempts: " + gameObject.name);
        }
    }

    public void ToggleNavMeshAgent()
    {
        navMeshAgent.enabled = !navMeshAgent.enabled;
    }
}
