using UnityEngine;
using UnityEngine.AI;

public class SaadhuMovementController : MonoBehaviour
{
    [Header("Component References: ")]
    [SerializeField] private NavMeshAgent navMeshAgent;
    public NavMeshAgent NavMeshAgent => navMeshAgent;

    [SerializeField] private Saadhu saadhu;

    private void Awake()
    {
        navMeshAgent ??= GetComponent<NavMeshAgent>();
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
                saadhu.Character.FrontSpriteObject.SetActive(true);
                saadhu.Character.BackSpriteObject.SetActive(false);
                saadhu.Character.FrontSprite.flipX = true;
                saadhu.ToggleCharacterFlipByDirection(true);
            }
            else
            {
                // Moving LEFT on screen (northwest in world)
                saadhu.Character.FrontSpriteObject.SetActive(false);
                saadhu.Character.BackSpriteObject.SetActive(true);
                saadhu.Character.BackSprite.flipX = true;
                saadhu.ToggleCharacterFlipByDirection(false);
            }
        }
        else
        {
            // Moving primarily along isometric Y axis (up-down on screen)
            if (isoY > 0)
            {
                // Moving UP on screen (northeast in world)
                saadhu.Character.FrontSpriteObject.SetActive(false);
                saadhu.Character.BackSpriteObject.SetActive(true);
                saadhu.Character.BackSprite.flipX = false;
                saadhu.ToggleCharacterFlipByDirection(true);
            }
            else
            {
                // Moving DOWN on screen (southwest in world)
                saadhu.Character.FrontSpriteObject.SetActive(true);
                saadhu.Character.BackSpriteObject.SetActive(false);
                saadhu.Character.FrontSprite.flipX = false;
                saadhu.ToggleCharacterFlipByDirection(true);
            }
        }
    }

    private void Update()
    {
        FlipPlayer();
    }

    public void MoveTo(Vector3 inFacilityPosition)
    {
        navMeshAgent.SetDestination(inFacilityPosition);
    }

    public void ToggleNavMeshAgent()
    {
        navMeshAgent.enabled = !navMeshAgent.enabled;
    }  
}

public class OnSaadhuClickedSignal
{

}