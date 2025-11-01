using NUnit.Framework;
using System.Collections.Generic;
using UnityEngine;

public class TempleConstructionSpawner : MonoBehaviour
{
    [SerializeField] private List<GameObject> constructionObjects;
    [SerializeField] private Transform constructionParentTransform;

    public void SpawnConstructionObject(int index)
    {
        if (!constructionParentTransform || constructionObjects.Count - 1 < index)
            return;

        ClearConstructionObjects();

        Instantiate(constructionObjects[index].gameObject, constructionParentTransform);
    }

    public void ClearConstructionObjects()
    {
        if (constructionParentTransform.childCount > 0)
        {
            for (int i = 0; i < constructionParentTransform.childCount; i++)
            {
                Destroy(constructionParentTransform.GetChild(i).gameObject);
            }
        }
    }
}
