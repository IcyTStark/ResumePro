using Nukebox.Games.CurrencyManager.Collection;
using Nukebox.Games.CurrencySystem.Enum;
using Nukebox.Games.CurrencyManager.Interfaces;
using Nukebox.Games.CurrencyManager.Utilities.Math;
using Nukebox.Games.CurrencyManager.Managers;

using Utils.ServiceLocator;
using Utils.Signals;

using UnityEngine;
using NaughtyAttributes;
using Nukebox.Games.Firebase.RemoteConfig.FirebaseCore.Manager;
using Nukebox.Games.RemoteConfig;
using System;
using Nukebox.Games.MissionSystem.Core;
using Nukebox.Games.CurrencyManager.Utilities;
using Nukebox.Games.Firebase.RemoteConfig.FirebaseCore.Wrapper;
using Nukebox.Games.GameSaveSystem.Data;

namespace Nukebox.Games.CurrencySystem.Economy
{
    public class EconomyManager : Singleton<EconomyManager>
    {
        #region Variables
        private ICreditManager<CurrencyType, MantissaExponent> _creditManager;

        public ICreditManager<CurrencyType, MantissaExponent> CreditManager => _creditManager;

        private ISignalManager signalManager;

        [SerializeField] [ReadOnly] private CurrencySaveData currencySaveData;
        private ICreditableCollection<CurrencyType, MantissaExponent> punyaCollection;

        [Header("Editor Test Variables: ")]
        [EnableIf("IsInPlayMode")] [SerializeField] private long currenyToAdd;
        [EnableIf("IsInPlayMode")] [SerializeField] private long currenyToSubtract;

        private bool IsInPlayMode() => Application.isPlaying;

        private IPunyaGenerator punyaGenerator;

        OnEconomyUpdatedSignal onEconomyUpdatedSignal;

        [SerializeField] private EconomyMissionConfigSO economyMissionConfigSO;

        #endregion

        #region Methods
        protected override void Awake()
        {
            base.Awake();
            signalManager = ServiceLocator.GetService<ISignalManager>();
            punyaGenerator = ServiceLocator.GetService<IPunyaGenerator>();

            onEconomyUpdatedSignal = new();
        }

        private void OnEnable()
        {
            signalManager.AddListener<OnDataLoadedSignal>(OnSaveDataLoaded);
        }

        private void OnDisable()
        {
            signalManager.RemoveListener<OnDataLoadedSignal>(OnSaveDataLoaded);
        }

        private void OnSaveDataLoaded(OnDataLoadedSignal onDataLoadedSignal)
        {
            currencySaveData = SaveSystemHelper.Currency.Data;

            if (!currencySaveData.isInitialized)
            {
                var walletFirebaseAsset = FirebaseAssetManager.Instance.GetFirebaseAsset<WalletFirebaseAsset>();

                // Assuming walletFirebaseAsset.StartingWallet is a long or double
                var startingAmount = new MantissaExponent(walletFirebaseAsset.StartingWallet, 0);

                if (FirebaseRemoteConfigWrapper.IsOldUser)
                {
                    var bonus = new MantissaExponent(1, 5); // 1L = 1 × 10^5
                    startingAmount = startingAmount.Add(bonus);
                }

                currencySaveData.SetPunya(startingAmount);

                //Setting offering to 0
                currencySaveData.SetOffering(0L);

                currencySaveData.isInitialized = true;
            }

            Save();

            // Initialize with saved punya amount
            var creditManager = new CreditManager<CurrencyType, MantissaExponent>();
            var punyaCollection = new CreditCollection<CurrencyType, MantissaExponent>(
                CurrencyType.punya,
                currencySaveData.GetPunya()
            );

            var offeringCollection = new CreditCollection<CurrencyType, MantissaExponent>(
                CurrencyType.offering,
                currencySaveData.GetOfferingAsMantissaExponent()
            );

            creditManager.AddCreditCollection(punyaCollection);
            creditManager.AddCreditCollection(offeringCollection);
            Initialize(creditManager);
        }


        // Initialize method for dependency injection
        public void Initialize(ICreditManager<CurrencyType, MantissaExponent> creditManager)
        {
            _creditManager = creditManager;
            InitializeCurrencies();
        }

        // Initialize some predefined currencies
        private void InitializeCurrencies()
        {
            var savedPunya = currencySaveData.GetPunya(); // returns MantissaExponent
            var punyaCollection = new CreditCollection<CurrencyType, MantissaExponent>(CurrencyType.punya, savedPunya);
            _creditManager.AddCreditCollection(punyaCollection);

            var savedOffering = currencySaveData.GetOfferingAsMantissaExponent();
            var offeringCollection = new CreditCollection<CurrencyType, MantissaExponent>(CurrencyType.offering, savedOffering);
            _creditManager.AddCreditCollection(offeringCollection);
        }

        // Add amount to a specific currency
        public void AddCurrency(CurrencyType currency, long amount)
        {
            var normalizedAmount = new MantissaExponent(amount, 0);

            float multiplier = (float)punyaGenerator.GetMultiplier();

            normalizedAmount = normalizedAmount.Multiply(multiplier);

            _creditManager.AddAmount(currency, normalizedAmount);

            UpdateAndSave(currency);

            signalManager.SendSignal(new OnEconomyUpdatedSignal());

            UpdatePunyaGainedMissionTracker(amount);

            Save();
        }

        public void AddCurrency(CurrencyType currency, MantissaExponent amount)
        {
            float multiplier = (float)punyaGenerator.GetMultiplier();

            MantissaExponent normalizedAmount = amount.Multiply(multiplier);

            _creditManager.AddAmount(currency, normalizedAmount);

            UpdateAndSave(currency);

            signalManager.SendSignal(new OnEconomyUpdatedSignal());

            if (amount.Exponent <= 18) 
            {
                long approxAmount = (long)(amount.ToDouble());
                UpdatePunyaGainedMissionTracker(approxAmount);
            }
            Save();
        }

        private void UpdatePunyaGainedMissionTracker(long amount)
        {
            foreach (var missionId in economyMissionConfigSO.MissionIDs)
            {
                MissionEvents.OnMissionProgress?.Invoke(missionId, amount);
            }
        }

        // Spend amount from a specific currency
        public bool SpendCurrency(CurrencyType currency, long amount)
        {
            var cost = new MantissaExponent(amount, 0);
            if (_creditManager.SpendAmount(currency, cost))
            {
                UpdateAndSave(currency);

                signalManager.SendSignal(new OnEconomyUpdatedSignal());

                return true;
            }
            return false;
        }

        public MantissaExponent GetCurrencyAmountRaw(CurrencyType currency)
        {
            var collection = _creditManager.GetCreditCollection(currency);
            return collection != null ? collection.Amount : new MantissaExponent(0, 0);
        }

        public void AddOffering(long amount)
        {
            var mantissaAmount = new MantissaExponent(amount, 0);
            _creditManager.AddAmount(CurrencyType.offering, mantissaAmount);
            UpdateAndSave(CurrencyType.offering);
            signalManager.SendSignal(new OnEconomyUpdatedSignal());
        }

        public bool SpendOffering(long amount)
        {
            var cost = new MantissaExponent(amount, 0);
            if (_creditManager.SpendAmount(CurrencyType.offering, cost))
            {
                UpdateAndSave(CurrencyType.offering);
                signalManager.SendSignal(new OnEconomyUpdatedSignal());
                return true;
            }
            return false;
        }

        public long GetOfferingAmount()
        {
            var amount = GetCurrencyAmountRaw(CurrencyType.offering);
            return (long)amount.ToDouble();
        }

        // Helper method to get offering as MantissaExponent (for internal use)
        public MantissaExponent GetOfferingAmountRaw()
        {
            return GetCurrencyAmountRaw(CurrencyType.offering);
        }

        private void UpdateAndSave(CurrencyType currency)
        {
            var amount = _creditManager.GetCreditCollection(currency).Amount;

            switch (currency)
            {
                case CurrencyType.punya:
                    currencySaveData.SetPunya(amount);
                    break;
                case CurrencyType.offering:
                    currencySaveData.SetOfferingFromMantissaExponent(amount);
                    break;
            }
            Save();
        }

        private async void Save()
        {
            SaveSystemHelper.Currency.Data = currencySaveData;

            //SaveManager.Instance.SaveData.currencySaveData = currencySaveData;
            //await SaveManager.Instance.SaveAsync();
        }

        #region Editor Buttons
        [Button]
        public void Initialize()
        {
            Initialize(new CreditManager<CurrencyType, MantissaExponent>());
        }

        [Button]
        public void AddCurrency()
        {
            AddCurrency(CurrencyType.punya, currenyToAdd);
        }

        [Button]
        public void SpendCurrency()
        {
            SpendCurrency(CurrencyType.punya, currenyToSubtract);
        }

        [Button]
        public void GetCurrencyAmount()
        {
            var collection = GetCurrencyAmountRaw(currency: CurrencyType.punya);
            Debug.Log($"[Currency] Amount: {collection.ToDouble()}");
        }

        [Button]
        public void SetCurrencyAmount()
        {
            var collection = GetCurrencyAmountRaw(currency: CurrencyType.punya);
            Debug.Log($"[Currency] Amount: {collection.ToDouble()}");
        }

        #endregion

        #endregion
    }
}

public class OnEconomyUpdatedSignal
{

}
