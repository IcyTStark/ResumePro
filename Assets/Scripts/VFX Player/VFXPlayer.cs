using System.Collections;
using System.Collections.Generic;
using UnityEngine;

using NaughtyAttributes;
using Nukebox.Games.CustomYieldInstructions;

public class VFXPlayer : MonoBehaviour
{
    [SerializeField] [ReadOnly] private List<GameObject> spawnedPrefab = new();
    [SerializeField] [ReadOnly] private ParticleSystem particle;

    public void PlayVFX(GameObject particleToSpawn, float deleteTime)
    {
        //GameObject vfx = Instantiate(particleToSpawn, transform.position, Quaternion.identity);
        GameObject vfx = SimplePool.Spawn(particleToSpawn, transform.position, Quaternion.identity);

        spawnedPrefab.Add(vfx);

        StartCoroutine(DestroyParticle(vfx, deleteTime));
    }

    private IEnumerator DestroyParticle(GameObject vfx, float deleteTime)
    {
        yield return YieldInstructionPool.WaitForSecondsPooled(deleteTime);

        spawnedPrefab.Remove(vfx);

        SimplePool.Despawn(vfx);

        //Destroy(vfx);
    }

    public void PlayVFX(ParticleSystem particleSystemToPlay)
    {
        this.particle = particleSystemToPlay;
        particle.Play();
    }
}