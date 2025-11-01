using System;
using AddressableManagement;
using Nukebox.Games.Feature.NightMode;
using UnityEngine;
using Utils.ServiceLocator;
using Utils.Signals;

namespace Nukebox.Games.Feature.Environment
{
    public class NightModeTempleHandler :  Singleton<NightModeTempleHandler>
    {
        private const string LOG_KEY = "[NightMode][Temples]";

        [Header("Asset keys")]
        [SerializeField] private string defaultTempleKey;
        [SerializeField] private string defaultShivKey;
        [SerializeField] private string defaultGaneshaKey;

        [SerializeField] private string nightModeTempleKey;
        [SerializeField] private string nightModeShivKey;
        [SerializeField] private string nightModeGaneshaKey;
        private ISignalManager signalManager;

        public GameObject TemplePrefab { get; private set; }
        public GameObject ShivPrefab { get; private set; }
        public GameObject GaneshaPrefab { get; private set; }

        public int ExpectedLoads => 3;

        private void OnEnable()
        {
            signalManager ??= ServiceLocator.GetService<ISignalManager>();
            signalManager?.AddListener<IntantiateTemplesSignal>(InstantiateAll);
        }

        private void OnDestroy()
        {
            signalManager?.RemoveListener<IntantiateTemplesSignal>(InstantiateAll);
        }

        public void LoadDefaultTemples(Action onComplete, Action<string> onError)
        {
            StartCoroutine(AddressableManager.Instance.LoadAsset<GameObject>(
                defaultTempleKey,
                prefab =>
                {
                    TemplePrefab = prefab;
                    onComplete?.Invoke();
                },
                err => onError?.Invoke($"{LOG_KEY} Temple load error: {err}")
            ));

            StartCoroutine(AddressableManager.Instance.LoadAsset<GameObject>(
                defaultShivKey,
                prefab =>
                {
                    ShivPrefab = prefab;
                    onComplete?.Invoke();
                },
                err => onError?.Invoke($"{LOG_KEY} Shiv load error: {err}")
            ));

            StartCoroutine(AddressableManager.Instance.LoadAsset<GameObject>(
                defaultGaneshaKey,
                prefab =>
                {
                    GaneshaPrefab = prefab;
                    onComplete?.Invoke();
                },
                err => onError?.Invoke($"{LOG_KEY} Ganesha load error: {err}")
            ));
        }


        public void LoadNightModeTemples(Action onComplete, Action<string> onError)
        {
            StartCoroutine(AddressableManager.Instance.LoadAsset<GameObject>(
                nightModeTempleKey,
                prefab =>
                {
                    TemplePrefab = prefab;
                    onComplete?.Invoke();
                },
                err => onError?.Invoke($"{LOG_KEY} Temple load error: {err}")
            ));

            StartCoroutine(AddressableManager.Instance.LoadAsset<GameObject>(
                nightModeShivKey,
                prefab =>
                {
                    ShivPrefab = prefab;
                    onComplete?.Invoke();
                },
                err => onError?.Invoke($"{LOG_KEY} Shiv load error: {err}")
            ));

            StartCoroutine(AddressableManager.Instance.LoadAsset<GameObject>(
                nightModeGaneshaKey,
                prefab =>
                {
                    GaneshaPrefab = prefab;
                    onComplete?.Invoke();
                },
                err => onError?.Invoke($"{LOG_KEY} Ganesha load error: {err}")
            ));
        }

        public void InstantiateAll(IntantiateTemplesSignal signal)
        {
            if (TemplePrefab != null) Instantiate(TemplePrefab);
            if (ShivPrefab != null) Instantiate(ShivPrefab);
            if (GaneshaPrefab != null) Instantiate(GaneshaPrefab);

            signalManager.SendSignal<StartRegisteringFacilitiesSignal>();
        }
    }

    public class IntantiateTemplesSignal { }
    public class StartRegisteringFacilitiesSignal { }
}
