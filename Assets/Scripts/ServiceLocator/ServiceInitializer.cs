using UnityEngine;
using Utils.Signals;

namespace Utils.ServiceLocator
{
    public class ServiceInitializer : Singleton<ServiceInitializer>
	{
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void InitializeServices()
        {
            CustomDebug.Log("ServiceInitializer", "Initializing services before scene loads...");
            ServiceLocator.RegisterService<ISignalManager>(new SignalManager());

            ServiceLocator.RegisterService<IPunyaGenerator>(new PunyaMultiplier());
            ServiceLocator.RegisterService<IDevoteeSpawner>(new DevoteeSpawnMultiplier());
            ServiceLocator.RegisterService<IDevoteePrayerManager>(new DevoteeVisitMultiplier());

            //ServiceLocator.RegisterService<IDebugManager>
        }

        protected override void Awake()
        {
            base.Awake();
            CustomDebug.Log("ServiceInitializer", "ServiceInitializer Awake called.");
        }
    }
}
