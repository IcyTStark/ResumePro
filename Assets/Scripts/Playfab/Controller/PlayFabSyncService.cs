using Nukebox.Games.Playfab.Interface;
using Nukebox.Games.Playfab.Model;
using PlayFab;
using PlayFab.ClientModels;
using System;
using System.Collections.Generic;
using UnityEngine;
using UserDataRecord = Nukebox.Games.Playfab.Model.UserDataRecord;
namespace Nukebox.Games.Playfab.Controller
{

    public class PlayFabSyncService : IPlayFabSyncService
    {
        public bool IsReady => PlayFabClientAPI.IsClientLoggedIn();
        public event Action<bool> OnLoginStateChanged;
        private bool _isInitialized = false;
        public void Initialize(Action<bool> onComplete = null)
        {
            if (_isInitialized)
            {
                onComplete?.Invoke(IsReady);
                return;
            }
            _isInitialized = true;
            onComplete?.Invoke(IsReady);
        }
        public void GetUserData(List<string> keys, Action<PlayFabResult<Dictionary<string, UserDataRecord>>> onComplete)
        {
            if (!IsReady)
            {
                onComplete?.Invoke(PlayFabResult<Dictionary<string, UserDataRecord>>.Failure("User not logged in"));
                return;
            }
            var request = new GetUserDataRequest
            {
                Keys = keys
            };
            PlayFabClientAPI.GetUserData(request,
                result => {
                    var dataRecords = new Dictionary<string, UserDataRecord>();
                    if (result.Data != null)
                    {
                        foreach (var kvp in result.Data)
                        {
                            dataRecords[kvp.Key] = new UserDataRecord
                            {
                                Value = kvp.Value.Value,
                                LastUpdated = kvp.Value.LastUpdated
                            };
                        }
                    }
                    onComplete?.Invoke(PlayFabResult<Dictionary<string, UserDataRecord>>.Success(dataRecords));
                },
                error => {
                    onComplete?.Invoke(PlayFabResult<Dictionary<string, UserDataRecord>>.Failure(error.ErrorMessage));
                });
        }
        public void UpdateUserData(Dictionary<string, string> data, Action<PlayFabResult<bool>> onComplete)
        {
            if (!IsReady)
            {
                onComplete?.Invoke(PlayFabResult<bool>.Failure("User not logged in"));
                return;
            }
            if (data == null || data.Count == 0)
            {
                onComplete?.Invoke(PlayFabResult<bool>.Success(true));
                return;
            }
            var request = new UpdateUserDataRequest
            {
                Data = data
            };
            PlayFabClientAPI.UpdateUserData(request,
                result => {
                    onComplete?.Invoke(PlayFabResult<bool>.Success(true));
                },
                error => {
                    onComplete?.Invoke(PlayFabResult<bool>.Failure(error.ErrorMessage));
                });
        }
    }
}