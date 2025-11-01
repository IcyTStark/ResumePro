using System;
using Nukebox.Games.Core;
using Nukebox.Games.Firebase.RemoteConfig.FirebaseCore;
using Nukebox.Games.GameSaveSystem.Data;
using UnityEngine;
using UnityEngine.UI;
using Utils.ServiceLocator;

namespace Nukebox.Games.ComeBackAarthi.DailyAaratiImageConfig
{
    public class DailyAartiImageManager : MonoBehaviour
    {
        #region Variables
        [Header("Configuration")]
        [SerializeField] private DailyAartiImageConfig config;

        [Header("Image Components")]
        [SerializeField] private Image backgroundImage;
        [SerializeField] private Image kalashImage;
        [SerializeField] private Image tableImage;

        private Transform[] managedObjects = new Transform[4];
        private DivinityLevelImageConfig currentConfig;

        private int currentDivinityLevel;
        #endregion

        #region Methods
        private void OnEnable()
        {
            Initialize();
            UpdateAartiVisuals();
        }

        private void Initialize()
        {
            // Get current divinity level from game data
            var gameData = SaveSystemHelper.GameData.Data;
            currentDivinityLevel = gameData.divinityLevel;

            Debug.Log($"[DailyAartiImageManager] Initialized - Divinity Level: {currentDivinityLevel}, Day Index: {currentDivinityLevel}");
        }

        public void UpdateAartiVisuals()
        {
            if (config == null)
            {
                Debug.LogWarning("[DailyAartiImageManager] Config is null!");
                return;
            }

            // Get configuration for current divinity level
            currentConfig = GetConfigForDivinityLevel(currentDivinityLevel);
            if (currentConfig == null)
            {
                Debug.LogError($"[DailyAartiImageManager] No config found for divinity level");
                return;
            }
            
            if (managedObjects != null)
                Array.Clear(managedObjects, 0, managedObjects.Length);

            int i =0;
            var ftueManager = ServiceLocator.GetService<FTUEManager>() ?? FindFirstObjectByType<FTUEManager>();
            foreach (var item in currentConfig.imageSet.objectTransforms)
            {
                var aaratiObject = ftueManager.Utilities.FindElementById(item.id);
                if (aaratiObject == null)
                    return;

                managedObjects[i] = aaratiObject.transform;
                i++;
            }

            if (currentConfig == null)
            {
                Debug.LogWarning($"[DailyAartiImageManager] No config found for divinity level {currentDivinityLevel}");
                return;
            }

            // Apply images based on current day
            ApplyDailyImages(currentConfig.imageSet);

            // Apply object transforms
            ApplyObjectTransforms(currentConfig.imageSet.objectTransforms);
        }

        private DivinityLevelImageConfig GetConfigForDivinityLevel(int divinityLevel)
        {
            if (config.divinityConfigs == null || config.divinityConfigs.Length == 0)
                return null;

            // Find exact match first
            foreach (var divinityConfig in config.divinityConfigs)
            {
                if (divinityConfig.divinityLevel == divinityLevel)
                    return divinityConfig;
            }

            // If no exact match, find the highest level that's <= current divinity level
            DivinityLevelImageConfig bestMatch = null;
            int bestLevel = -1;

            foreach (var divinityConfig in config.divinityConfigs)
            {
                if (divinityConfig.divinityLevel <= divinityLevel && divinityConfig.divinityLevel > bestLevel)
                {
                    bestMatch = divinityConfig;
                    bestLevel = divinityConfig.divinityLevel;
                }
            }

            return bestMatch;
        }

        private void ApplyDailyImages(AartiImageSet imageSet)
        {
            if (imageSet == null) return;

            // Apply background image
            if (backgroundImage != null && imageSet.backgroundImage != null)
            {
                backgroundImage.sprite = imageSet.backgroundImage;
            }

            // Apply kalash image
            if (kalashImage != null && imageSet.kalashImages != null)
            {
                kalashImage.sprite = imageSet.kalashImages;
            }

            // Apply table image
            if (tableImage != null && imageSet.tableImages != null)
            {
                tableImage.sprite = imageSet.tableImages;
            }
        }

        private void ApplyObjectTransforms(AartiObjectTransform[] transforms)
        {
            if (transforms == null || transforms.Length == 0) return;

            for (int i = 0; i < transforms.Length && i < managedObjects.Length; i++)
            {
                if (managedObjects[i] == null) continue;

                var transformData = transforms[i];
                var targetObject = managedObjects[i].gameObject;

                // Enable/Disable object
                targetObject.SetActive(transformData.enableObject);

                if (!transformData.enableObject) continue;

                // Apply transforms
                ApplyTransformImmediate(managedObjects[i], transformData);
            }
        }

        private void ApplyTransformImmediate(Transform transform, AartiObjectTransform transformData)
        {
            // --- Position ---
            //if (transformData.useLocalPosition)
            //    transform.localPosition = transformData.position;
            //else
            //    transform.position = transformData.position;

            // --- Rotation ---
            if (transformData.useLocalRotation)
                transform.localRotation = Quaternion.Euler(transformData.rotation);
            else
                transform.rotation = Quaternion.Euler(transformData.rotation);

            // --- Scale ---
            transform.localScale = transformData.scale;

            // --- UI-specific (RectTransform) ---
            if (transform is RectTransform rectTransform)
            {
                rectTransform.anchorMin = transformData.anchorMin;
                rectTransform.anchorMax = transformData.anchorMax;
                rectTransform.anchoredPosition = transformData.position;
            }
        }
        #endregion
    }
}
