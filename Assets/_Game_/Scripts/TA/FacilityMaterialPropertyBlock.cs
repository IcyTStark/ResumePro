using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class FacilityMaterialPropertyBlock : MonoBehaviour
{
    [SerializeField, Range(0.0f, 1.0f)]
    private float lerpTime = 0f;

    private Material material;

    private void Start()
    {
        //ValidateRefs();
        material = GetComponent<SpriteRenderer>().material;

        material.SetFloat("unity_LerpTime", lerpTime);
    }

    void ValidateRefs()
    {
        if (!material)
        {
            material = GetComponent<SpriteRenderer>().material;
        }

    }

    private void Update()
    {
        material.SetFloat("_LerpTime", lerpTime);
    }
}
