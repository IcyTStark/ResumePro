using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public class DissolveAnimatorBridge : MonoBehaviour
{
    private Material runtimeMaterial;
    private Animator animator;

    [Header("Animator Link")]
    public string fadeParameter = "Fade"; // Animator parameter name

    private static readonly int fadePropertyID = Shader.PropertyToID("_Fade");

    void Awake()
    {
        SetupMaterial();
        animator = GetComponent<Animator>();
        if (animator == null)
            animator = GetComponentInParent<Animator>();
    }

    void OnEnable()
    {
        SetupMaterial();
    }

    void SetupMaterial()
    {
        var img = GetComponent<Image>();
        if (img != null && img.material != null)
        {
            if (runtimeMaterial == null)
            {
                runtimeMaterial = Instantiate(img.material);
                img.material = runtimeMaterial;
            }
        }
    }

    void Update()
    {
        if (runtimeMaterial == null || animator == null) return;

        float fadeValue = animator.GetFloat(fadeParameter);
        runtimeMaterial.SetFloat(fadePropertyID, fadeValue);
    }
}
