using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Nukebox.Games.Firebase.RemoteConfig.FirebaseCore;
using UnityEngine;

public class ProbabilityConfig<T> : FirebaseAsset, IProbabilityConfig<T>
{
    [SerializeField] [JsonProperty]private List<T> items;
    [SerializeField][JsonProperty][Range(0, 100)] private List<int> weights;

    public IReadOnlyList<T> Items => items;
    //{
    //    //get
    //    //{
    //    //    Debug.LogError("**** Getting and sending new list");
    //    //    List<T> newList = new(items);
    //    //    return newList;
    //    //}
    //}

    public IReadOnlyList<int> Weights => weights;

    private void OnValidate()
    {
        ValidateConfig();
    }

    public virtual Dictionary<T, int> GetWeightDictionary()
    {
        ValidateConfig();
        var dict = new Dictionary<T, int>();

        for (int i = 0; i < items.Count; i++)
        {
            dict[(T)(object)items[i]] = weights[i];
        }

        return dict;

        //return items.Zip(weights, (item, weight) => new { item, weight })
        //            .ToDictionary(x => x.item, x => x.weight);
    }

    private void ValidateConfig()
    {
        if (items.Count != weights.Count)
            Debug.LogError($"[{name}] Items and weights must have the same count.");

        if (weights.Any(w => w < 0))
            Debug.LogError($"[{name}] Negative weights are not allowed.");

        if (items.Count == 0)
            Debug.LogWarning($"[{name}] No items defined.");

        if (items.Distinct().Count() != items.Count)
            Debug.LogError($"[{name}] Duplicate items found.");
    }
}