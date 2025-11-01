using UnityEngine;

public class Character : MonoBehaviour
{
    [SerializeField] private Animator characterAnimator;
    [SerializeField] private SpriteRenderer frontSprite;
    [SerializeField] private SpriteRenderer backSprite;

    [SerializeField] private GameObject frontSpriteObject;
    [SerializeField] private GameObject backSpriteObject;

    [SerializeField] private GameObject characterShadow;

    public Animator CharacterAnimator => characterAnimator;
    public SpriteRenderer FrontSprite => frontSprite;
    public SpriteRenderer BackSprite => backSprite;

    public GameObject FrontSpriteObject => frontSpriteObject;
    public GameObject BackSpriteObject => backSpriteObject;

    public GameObject CharacterShadow => characterShadow;
}
