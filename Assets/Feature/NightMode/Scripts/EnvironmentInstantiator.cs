using System;
using AddressableManagement;
using Nukebox.Games.Feature.Environment;
using UnityEngine;
using Utils.ServiceLocator;
using Utils.Signals;

namespace Nukebox.Games.Feature.NightMode
{
    public class EnvironmentInstantiator :  MonoBehaviour
    {
        private const string LOG_KEY = "[NightMode][EnvironmentInstantiator]";

        [Header("Spawn Settings")]
        [SerializeField] private EnvironmentFirebaseConfig remoteConfig;

        private ISignalManager signalManager;

        public bool IsEnvironmentAssetReady()
        {
            var isReady = AddressableManager.Instance.IsInitialized &&
                   AddressableManager.Instance.IsAssetLoaded(remoteConfig.EnvironmentPrefabKey);
            Debug.Log($"{LOG_KEY} IsEnvironmentAssetReady : {isReady}");
            return isReady;
        }

        private void Start()
        {
            signalManager ??= ServiceLocator.GetService<ISignalManager>();

            if (!remoteConfig.IsEnabled())
            {
                Debug.Log($"{LOG_KEY} EnvironmentSwitching not enabled. Instantiating default.");
                InstantiateDefaultEnvironment();
                return;
            }

            if (!IsEnvironmentAssetReady())
            {
                Debug.Log($"{LOG_KEY} Environment asset not ready. Instantiating default.");
                InstantiateDefaultEnvironment();
                return;
            }

            // Load environment via addressables
            StartCoroutine(AddressableManager.Instance.LoadAsset<GameObject>(
                remoteConfig.EnvironmentPrefabKey,
                OnEnvironmentLoaded,
                OnEnvironmentLoadedError));
        }

        private void InstantiateDefaultEnvironment()
        {
            try
            {
                var defaultPrefab = NightModeEnvironmentPrefabHandler.Instance.DefaultEnvironment;
                Instantiate(defaultPrefab);
                InitTemples();
            }
            catch (Exception e)
            {
                Debug.LogError($"{LOG_KEY} Failed to instantiate default environment: {e}");
            }
        }

        private void OnEnvironmentLoadedError(string error)
        {
            Debug.Log($"{LOG_KEY} OnEnvironmentLoadedError : {error}");

            try
            {
                var defaultPrefab = NightModeEnvironmentPrefabHandler.Instance.DefaultEnvironment;
                Instantiate(defaultPrefab);
                InitTemples();
            }
            catch (Exception e)
            {
                Debug.LogError($"{LOG_KEY} : {e}");
            }
        }

        private void OnEnvironmentLoaded(GameObject prefab)
        {
            Debug.Log($"{LOG_KEY} OnEnvironmentLoaded");

            InstantiateEnvironment(prefab);
        }

        private void InstantiateEnvironment(GameObject prefab)
        {
            Debug.Log($"{LOG_KEY} InstantiateEnvironment : {prefab.name}");

            Instantiate(prefab, this.gameObject.transform);

            Debug.Log($"{LOG_KEY} InstantiateEnvironment : {prefab.name} ---> complete");
            InitTemples();
        }

        private void InitTemples()
        {
            signalManager ??= ServiceLocator.GetService<ISignalManager>();
            signalManager.SendSignal<IntantiateTemplesSignal>();
        }
    }
}
