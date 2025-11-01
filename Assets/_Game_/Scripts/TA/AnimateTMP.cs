using NaughtyAttributes;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

[RequireComponent(typeof(TMP_Text))]
public class AnimateTMP : MonoBehaviour
{
    [SerializeField] private float lerpDuration = 3f;

    private TMP_Text text;
    private Mesh mesh;
    private Vector3[] vertices;
    private List<Vector2> endPositions;

    private void Awake()
    {
        text = GetComponent<TMP_Text>();
    }

    [Button]
    public void OnStartEffect()
    {
        text.ForceMeshUpdate();
        mesh = text.mesh;
        vertices = mesh.vertices;
        endPositions = new List<Vector2>();
        foreach (var v in vertices)
        {
            endPositions.Add(v);
        }
        for (int i = 0; i < endPositions.Count; i++)
        {
            vertices[i] = Vector3.zero;
        }

        StartCoroutine(OnAnimateText());

        Debug.Log($"{vertices.Length} vertices");
    }

    private IEnumerator OnAnimateText()
    {
        var timeInterval = lerpDuration / text.textInfo.characterCount;
        var wait = new WaitForSeconds(timeInterval);
        for (int i = 0; i < text.textInfo.characterCount; i++)
        {
            TMP_CharacterInfo c = text.textInfo.characterInfo[i];
            int index = c.vertexIndex;

            var offset = endPositions[index];
            vertices[index] = offset;
            offset = endPositions[index + 1];
            vertices[index + 1] = offset;
            offset = endPositions[index + 2];
            vertices[index + 2] = offset;
            offset = endPositions[index + 3];
            vertices[index + 3] = offset;

            mesh.vertices = vertices;
            text.canvasRenderer.SetMesh(mesh);
            yield return wait;
        }
    }
}
