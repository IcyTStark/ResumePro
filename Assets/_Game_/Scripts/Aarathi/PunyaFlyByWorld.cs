using UnityEngine;
using TMPro;
using System.Collections;
using Nukebox.Games.CustomYieldInstructions;

public class PunyaFlyByWorld : MonoBehaviour
{
    [SerializeField] private TextMeshPro punyaText;

    private float despawnTime = 1f;
    private Coroutine despawnCoroutine;

    public void Initialize(string reward, float lifetime = 1f)
    {
        punyaText.text = $"+{reward}";
        despawnTime = lifetime;
    }

    private void OnEnable()
    {
        // This runs every time the object is spawned from pool
        // Start the despawn coroutine
        if (despawnCoroutine != null)
        {
            StopCoroutine(despawnCoroutine);
        }
        despawnCoroutine = StartCoroutine(DespawnAfterLifetime());
    }

    private void OnDisable()
    {
        // Clean up when returning to pool
        if (despawnCoroutine != null)
        {
            StopCoroutine(despawnCoroutine);
            despawnCoroutine = null;
        }
    }

    private IEnumerator DespawnAfterLifetime()
    {
        yield return YieldInstructionPool.WaitForSecondsPooled(despawnTime);

        // Return to pool instead of destroying
        SimplePool.Despawn(gameObject);
        despawnCoroutine = null;
    }

    // Optional: Method to manually despawn if needed
    public void Despawn()
    {
        if (despawnCoroutine != null)
        {
            StopCoroutine(despawnCoroutine);
            despawnCoroutine = null;
        }
        SimplePool.Despawn(gameObject);
    }
}