using System;
using System.Collections;
using System.Threading;
using Cysharp.Threading.Tasks;
using Nukebox.Games.API.Core.Exceptions;
using Nukebox.Games.API.Data.Requests.SevaId;
using Nukebox.Games.API.Data.Responses.SevaId;
using Nukebox.Games.SevaId.Data;
using Nukebox.Games.SevaId.Data.Enum;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Nukebox.Games.API.DependencyInjection;
using Nukebox.Games.SevaId.Controllers;
using System.Security.Cryptography;
using System.Text;
using Nukebox.Games.API.Data.Entities;
using System.Threading.Tasks;
using PlayFab;
using Nukebox.Games.Playfab.Controller;
using Nukebox.Games.Localization.Mono;
using Nukebox.Games.Analytics.Core;
using static UnityEngine.Rendering.STP;

namespace Nukebox.Games.SevaId
{
    public class SevaIdManager : MonoBehaviour
    {
        #region UI References - Existing Hierarchy

        [Header("Main UI References")]
        [SerializeField] private GameObject canvasSanID;
        [SerializeField] private GameObject blackBlur;
        [SerializeField] private GameObject parentID;
        [SerializeField] private Button btnClose;

        public bool IsLoginActive => parentID.activeSelf;

        [Header("Screen Parents")]
        [SerializeField] private GameObject parentCreateID;
        [SerializeField] private GameObject parentVerify;
        [SerializeField] private GameObject parentIDCreated;

        [Header("Create ID Screen (Parent_CreateID)")]
        [SerializeField] private GameObject parentPhoneNumbar;
        [SerializeField] private GameObject parentOTP;
        [SerializeField] private Button btnCreateIDContinue;
        [SerializeField] private Button btnNotNow;

        [Header("Phone Number Screen (Parent_PhoneNumbar)")]
        [SerializeField] private TMP_Text txtPhoneNumber;
        [SerializeField] private TMP_Text txtCountryCode;
        [SerializeField] private Button btnPhoneContinue;
        [SerializeField] private TMP_Text txtPhoneDesc;
        [SerializeField] private Toggle phoneWhatsAppToggle;
        [SerializeField] private TMP_Text txtPhoneToggleDesc;
        [SerializeField] private TMP_InputField phnNumber;

        [Header("OTP Screen (Parent_OTP)")]
        [SerializeField] private TMP_Text txtOTPInput;
        [SerializeField] private Button btnOTPContinue;
        [SerializeField] private TMP_Text txtOTPDesc;
        [SerializeField] private Button btnResendOTP;              // NEW: Resend OTP button
        [SerializeField] private TMP_Text txtResendTimer;          // NEW: Timer display text
        [SerializeField] private Toggle otpWhatsAppToggle;
        [SerializeField] private TMP_Text txtOTPToggleDesc;
        [SerializeField] private TMP_InputField otpNumber;

        [Header("Success Screen (Parent_IDCreated)")]
        [SerializeField] private Button btnSuccessContinue;
        [SerializeField] private TMP_Text txtSuccessDesc;

        [Header("Error Display")]
        [SerializeField] private GameObject parentPhoneError;      // NEW: Phone screen error container (ParentError)
        [SerializeField] private GameObject parentOTPError;        // NEW: OTP screen error container (ParentError)

        private static readonly string SECRET_KEY = "TecHtreEiTSYsteM";
        private static readonly string IV = "TecHtreEiTSYsteM";
        #endregion

        #region Configuration

        [Header("Configuration")]
        [SerializeField] private string defaultCountryCode = "+91";
        [SerializeField] private float otpResendCooldown = 30f;
        [SerializeField] private int maxOtpLength = 6;
        [SerializeField] private bool enableDebugLogs = true;
        [SerializeField] private int maxOtpResendAttempts = 3;     // NEW: Max resend attempts

        [Header("Validation Settings")]
        [SerializeField] private int minPlayerNameLength = 3;
        [SerializeField] private int maxPlayerNameLength = 16;

        #endregion

        #region Private Fields

        private SevaIdUIState currentState = SevaIdUIState.Hidden;
        private TriggerType currentTrigger;
        private CancellationTokenSource cancellationTokenSource;

        private string currentMobileNumber = "";
        private string currentOTP = "";
        private string currentReferenceId = "";

        // OTP Management
        private float otpResendTimer;
        private bool canResendOtp = false;
        private int otpResendAttempts = 0;                         // NEW: Track resend attempts

        private bool isEditingMobile = false;
        private bool isEditingOTP = false;
        private string mobileNumber;
        private bool loginThroughTruecaller = false;

        public static event Action<bool> OnSevaIdCreated;
        public static event Action<TriggerType> OnSevaIdTriggered;
        public static event Action<SevaIdUIState> OnStateChanged;

        #endregion

        #region Unity Lifecycle

        void Start()
        {
            InitializeUI();
            SetupVirtualKeyboard();
            CheckExistingSevaId();
        }

        void Update()
        {
            HandleOtpResendTimer();
            //HandleVirtualKeyboardInput();
        }

        void OnDestroy()
        {
            cancellationTokenSource?.Cancel();
            cancellationTokenSource?.Dispose();
        }

        #endregion

        #region Public Methods

        public void TriggerSevaIdCreation(TriggerType triggerType)
        {
            if (!ShouldShowSevaIdCreation(triggerType))
            {
                LogDebug($"Seva ID creation skipped for trigger: {triggerType}");
                return;
            }

            LogDebug($"Seva ID creation triggered by: {triggerType}");
            currentTrigger = triggerType;

            OnSevaIdTriggered?.Invoke(triggerType);
            ShowSevaIdCreationPopup();
        }

        public void TriggerSevaIdCreationForIAP(string productId, float amount, string productName = "")
        {
            TriggerSevaIdCreation(TriggerType.InAppPurchase);
        }

        #endregion

        #region UI State Management

        private void InitializeUI()
        {
            SetupButtonListeners();
            SetupInputListeners();

            if (txtCountryCode != null)
                txtCountryCode.text = defaultCountryCode;

            HideAllScreens();
            LogDebug("SevaIdManager initialized with existing UI hierarchy");
        }

        private void SetupButtonListeners()
        {
            btnClose?.onClick.AddListener(OnClosePopup);
            btnCreateIDContinue?.onClick.AddListener(OnCreateSevaIdYes);
            btnNotNow?.onClick.AddListener(OnCreateSevaIdNo);
            btnPhoneContinue?.onClick.AddListener(OnSubmitMobile);
            btnOTPContinue?.onClick.AddListener(OnVerifyOtp);
            btnResendOTP?.onClick.AddListener(OnResendOTP);         // NEW: Resend OTP handler
            btnSuccessContinue?.onClick.AddListener(OnContinueFromSuccess);
        }

        private void SetupInputListeners()
        {
            txtPhoneNumber.gameObject.TryGetComponent(out phnNumber);
            txtOTPInput.gameObject.TryGetComponent(out otpNumber);
            phnNumber.text = "";
            otpNumber.text = "";

            if (phnNumber != null)
                phnNumber.onValueChanged.AddListener(OnPhoneNumberChanged);

            if (otpNumber != null)
                otpNumber.onValueChanged.AddListener(OnOtpChanged);
        }

        private void OnPhoneNumberChanged(string value)
        {
            currentMobileNumber = value;
            UpdatePhoneDisplay();
            HideError(parentPhoneError);                            // NEW: Clear error on input
        }

        private void OnOtpChanged(string value)
        {
            currentOTP = value;
            UpdateOTPDisplay();
            HideError(parentOTPError);                              // NEW: Clear error on input
        }

        private void SetupVirtualKeyboard()
        {
#if UNITY_ANDROID || UNITY_IOS
            SetupMobileInput();
#else
            SetupDesktopInput();
#endif
        }

        private void SetUIState(SevaIdUIState newState)
        {
            if (currentState == newState) return;

            LogDebug($"UI State: {currentState} → {newState}");
            currentState = newState;

            HideAllScreens();
            ClearAllErrors();                                       // NEW: Clear errors on state change

            blackBlur.SetActive(true);
            parentID.SetActive(true);
            btnClose.gameObject.SetActive(true);

            switch (newState)
            {
                case SevaIdUIState.Hidden:
                    canvasSanID?.SetActive(false);
                    break;

                case SevaIdUIState.CreationPrompt:
                    canvasSanID?.SetActive(true);
                    parentCreateID?.SetActive(true);
                    break;

                case SevaIdUIState.MobileEntry:
                    TrueCallerManager.Instance.OnTrueCallerResult += (result) =>
                    {
                        if (!result.IsSuccess)
                        {
                            loginThroughTruecaller = false;
                            txtPhoneNumber.text = string.Empty;
                            phnNumber.text = string.Empty;
                            canvasSanID?.SetActive(true);
                            parentVerify?.SetActive(true);
                            parentPhoneNumbar?.SetActive(true);
                            parentOTP?.SetActive(false);
                            SetupPhoneScreen();
                        }
                        else
                        {
                            loginThroughTruecaller = true;

                            SaveAuthenticationResponse(new CustomerVerificationResponse
                            {
                                refresh_token = result.RefreshToken,
                                access_token = result.AccessToken,
                                nbid = result.Profile?.nbid,
                                message = $"Welcome {result.Profile?.firstName} {result.Profile?.lastName}",
                                status = result.Status,
                                referenceId = result.Profile?.emailId,
                                timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds()
                            });

                            bool whatsappUpdates = GetWhatsAppPreference();
                            SevaIdDataManager.SaveWhatsAppUpdatesPreference(whatsappUpdates);
                            SevaIdDataManager.SavePlayerName(result.Profile?.firstName);

                            LogDebug($"OTP verification successful. NBID: {result.Profile?.nbid}");

                            SetUIState(SevaIdUIState.Success);
                            ShowLoadingState(false);
                            OnSevaIdCreated?.Invoke(true);
                        }
                    };

                    TrueCallerManager.Instance.OpenTrueCaller();
                    break;

                case SevaIdUIState.OTPVerification:
                    otpNumber.text = string.Empty;
                    canvasSanID?.SetActive(true);
                    parentVerify?.SetActive(true);
                    parentPhoneNumbar?.SetActive(false);
                    parentOTP?.SetActive(true);
                    SetupOTPScreen();
                    break;

                case SevaIdUIState.Success:
                    AnalyticsManager.Instance.LogEvent(AnalyticsEventNames.LoginSuccess, AnalyticsProviders.Firebase,
                        new AnalyticsParameter(AnalyticsParameterNames.Mode, loginThroughTruecaller ? "truecaller" : "sms"));
                    canvasSanID?.SetActive(true);
                    parentIDCreated?.SetActive(true);
                    SetupSuccessScreen();
                    break;
            }

            OnStateChanged?.Invoke(newState);
        }

        private void HideAllScreens()
        {
            parentCreateID?.SetActive(false);
            parentVerify?.SetActive(false);
            parentIDCreated?.SetActive(false);
            parentPhoneNumbar?.SetActive(false);
            parentOTP?.SetActive(false);
            blackBlur.SetActive(false);
            parentID.SetActive(false);
            btnClose.gameObject.SetActive(false);
        }

        #endregion

        #region Screen Setup Methods

        private void SetupPhoneScreen()
        {
            currentMobileNumber = "";

            if (phnNumber != null)
                phnNumber.text = string.Empty;

            if (txtPhoneNumber != null)
                txtPhoneNumber.text = string.Empty;

            UpdatePhoneDisplay();
            isEditingMobile = true;
            isEditingOTP = false;
        }

        private void SetupOTPScreen()
        {
            currentOTP = "";
            otpResendAttempts = 0;                                  // NEW: Reset resend attempts
            UpdateOTPDisplay();
            StartOtpCountdown();

            isEditingMobile = false;
            isEditingOTP = true;
        }

        private void SetupSuccessScreen()
        {
            isEditingMobile = false;
            isEditingOTP = false;
        }

        #endregion

        #region Virtual Keyboard Input Handling

#if UNITY_ANDROID || UNITY_IOS
        private void SetupMobileInput() { }

        private void HandleVirtualKeyboardInput()
        {
            if (isEditingMobile)
                HandleMobileNumberInput();
            else if (isEditingOTP)
                HandleOTPInput();
        }

        private void HandleMobileNumberInput()
        {
            currentMobileNumber = txtPhoneNumber.text;
            UpdatePhoneDisplay();
        }

        private void HandleOTPInput()
        {
            foreach (char c in UnityEngine.Input.inputString)
            {
                if (c == '\b')
                {
                    if (currentOTP.Length > 0)
                    {
                        currentOTP = currentOTP.Substring(0, currentOTP.Length - 1);
                        UpdateOTPDisplay();
                    }
                }
                else if (char.IsDigit(c) && currentOTP.Length < maxOtpLength)
                {
                    currentOTP += c;
                    UpdateOTPDisplay();
                }
            }
        }
#else
        private void SetupDesktopInput() { }
        
        private void HandleVirtualKeyboardInput()
        {
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            {
                switch (currentState)
                {
                    case SevaIdUIState.MobileEntry:
                        if (IsValidMobileNumber(currentMobileNumber))
                            OnSubmitMobile();
                        break;
                    case SevaIdUIState.OTPVerification:
                        if (currentOTP.Length == maxOtpLength)
                            OnVerifyOtp();
                        break;
                }
            }
            
            if (isEditingMobile)
                HandleDesktopMobileInput();
            else if (isEditingOTP)
                HandleDesktopOTPInput();
        }
        
        private void HandleDesktopMobileInput()
        {
            foreach (char c in Input.inputString)
            {
                if (c == '\b')
                {
                    if (currentMobileNumber.Length > 0)
                    {
                        currentMobileNumber = currentMobileNumber.Substring(0, currentMobileNumber.Length - 1);
                        UpdatePhoneDisplay();
                    }
                }
                else if (char.IsDigit(c) && currentMobileNumber.Length < 10)
                {
                    currentMobileNumber += c;
                    UpdatePhoneDisplay();
                }
            }
        }
        
        private void HandleDesktopOTPInput()
        {
            foreach (char c in Input.inputString)
            {
                if (c == '\b')
                {
                    if (currentOTP.Length > 0)
                    {
                        currentOTP = currentOTP.Substring(0, currentOTP.Length - 1);
                        UpdateOTPDisplay();
                    }
                }
                else if (char.IsDigit(c) && currentOTP.Length < maxOtpLength)
                {
                    currentOTP += c;
                    UpdateOTPDisplay();
                }
            }
        }
#endif

        #endregion

        #region Display Update Methods

        private void UpdatePhoneDisplay()
        {
            if (txtPhoneNumber != null)
            {
                string displayNumber = FormatPhoneNumber(currentMobileNumber);
                txtPhoneNumber.text = displayNumber;
            }

            bool isValid = IsValidMobileNumber(currentMobileNumber);
            SetButtonInteractable(btnPhoneContinue, isValid);
        }

        private void UpdateOTPDisplay()
        {
            if (txtOTPInput != null)
            {
                string displayOTP = FormatOTP(currentOTP);
                txtOTPInput.text = displayOTP;
            }

            bool isValid = currentOTP.Length == maxOtpLength;
            SetButtonInteractable(btnOTPContinue, isValid);
        }

        private string FormatPhoneNumber(string phoneNumber)
        {
            if (phoneNumber.Length <= 5)
                return phoneNumber;

            return phoneNumber.Substring(0, 5) + " " + phoneNumber.Substring(5);
        }

        private string FormatOTP(string otp)
        {
            if (string.IsNullOrEmpty(otp))
                return "_ _ _ _ _ _";

            string formatted = "";
            for (int i = 0; i < maxOtpLength; i++)
            {
                if (i < otp.Length)
                    formatted += otp[i];
                else
                    formatted += "_";

                if (i < maxOtpLength - 1)
                    formatted += " ";
            }

            return formatted;
        }

        #endregion

        #region Button Event Handlers

        private void OnCreateSevaIdYes()
        {
            LogDebug("User chose to create Seva ID");
            SetUIState(SevaIdUIState.MobileEntry);
        }

        private void OnCreateSevaIdNo()
        {
            LogDebug("User declined Seva ID creation");
            SetUIState(SevaIdUIState.Hidden);

            if (currentTrigger == TriggerType.InAppPurchase)
                HandleAnonymousDonation();
        }

        private void OnSubmitMobile()
        {
            if (ValidateMobileNumber(currentMobileNumber))
                SubmitMobileNumberAsync(currentMobileNumber).Forget();
        }

        private void OnVerifyOtp()
        {
            if (ValidateOtp(currentOTP))
                VerifyOtpAsync(currentOTP).Forget();
        }

        // NEW: Resend OTP handler
        private void OnResendOTP()
        {
            if (!canResendOtp)
            {
                ShowError(parentOTPError);
                ShowToast($"Please wait {Mathf.CeilToInt(otpResendTimer)} seconds before resending");
                return;
            }

            if (otpResendAttempts >= maxOtpResendAttempts)
            {
                ShowError(parentOTPError);
                ShowToast("Maximum resend attempts reached. Please try again later.");
                return;
            }

            ResendOTPAsync().Forget();
        }

        private void OnContinueFromSuccess()
        {
            SetUIState(SevaIdUIState.Hidden);
        }

        private void OnClosePopup()
        {
            LogDebug("User closed Seva ID popup");
            SetUIState(SevaIdUIState.Hidden);

            if (currentTrigger == TriggerType.InAppPurchase)
                HandleAnonymousDonation();
        }

        #endregion

        #region Internet Connectivity

        // NEW: Check internet connectivity
        private bool CheckInternetConnection()
        {
            if (Application.internetReachability == NetworkReachability.NotReachable)
            {
                LogDebug("No internet connection detected");
                return false;
            }
            return true;
        }

        // NEW: Show no internet error
        private void ShowNoInternetError(GameObject errorContainer)
        {
            ShowError(errorContainer);
            ShowToast("No internet connection. Please check your network and try again.");
        }

        #endregion

        #region API Integration

        private async UniTaskVoid SubmitMobileNumberAsync(string mobileNumber)
        {
            // NEW: Check internet before API call
            if (!CheckInternetConnection())
            {
                ShowNoInternetError(parentPhoneError);
                return;
            }

            try
            {
                ShowLoadingState(true);
                cancellationTokenSource = new CancellationTokenSource();

                SevaIdDataManager.SaveMobileNumber(mobileNumber);

                var request = new VerifyCustomerRequest
                {
                    mobileNumber = EncryptMobileNumber("91" + mobileNumber)
                };

                var apiService = EnhancedApiServiceContainer.Instance.ApiService;
                var response = await apiService.VerifyCustomer(request, cancellationTokenSource.Token);

                currentReferenceId = response.referenceId;
                this.mobileNumber = request.mobileNumber;

                LogDebug($"Customer verification successful. Status: {response.memberStatus}");

                if (!string.IsNullOrEmpty(response.access_token))
                {
                    SaveAuthenticationResponse(response);
                    SetUIState(SevaIdUIState.Success);
                }
                else
                {
                    SetUIState(SevaIdUIState.OTPVerification);
                }

                ShowLoadingState(false);
            }
            catch (Exception ex)
            {
                ShowLoadingState(false);
                HandleApiError(ex, "Mobile verification failed", parentPhoneError);
            }
        }

        private async UniTaskVoid VerifyOtpAsync(string otp)
        {
            // NEW: Check internet before API call
            if (!CheckInternetConnection())
            {
                ShowNoInternetError(parentOTPError);
                return;
            }

            try
            {
                ShowLoadingState(true);
                cancellationTokenSource = new CancellationTokenSource();

                var request = new VerifyOTPRequest
                {
                    playfabBean = new PlayfabBean[]
                    {
                        new PlayfabBean
                        {
                            titleId = PlayFabSettings.staticSettings.TitleId,
                            masterPlayerId = PlayFabAuthManager.masterPlayerId,
                            titlePlayerId = PlayFabAuthManager.titlePlayerId
                        }
                    },
                    otp = EncryptOtp(otp),
                    referenceId = currentReferenceId
                };

                var apiService = EnhancedApiServiceContainer.Instance.ApiService;
                var response = await apiService.VerifyOTP(request, cancellationTokenSource.Token);

                SaveAuthenticationResponse(response);

                bool whatsappUpdates = GetWhatsAppPreference();
                SevaIdDataManager.SaveWhatsAppUpdatesPreference(whatsappUpdates);

                string playerName = GenerateDefaultPlayerName();
                SevaIdDataManager.SavePlayerName(playerName);

                LogDebug($"OTP verification successful. NBID: {response.nbid}");

                SetUIState(SevaIdUIState.Success);
                ShowLoadingState(false);

                OnSevaIdCreated?.Invoke(true);
            }
            catch (Exception ex)
            {
                ShowLoadingState(false);
                HandleApiError(ex, "OTP verification failed", parentOTPError);
            }
        }

        // NEW: Resend OTP implementation
        private async UniTaskVoid ResendOTPAsync()
        {
            // Check internet before API call
            if (!CheckInternetConnection())
            {
                ShowNoInternetError(parentOTPError);
                return;
            }

            try
            {
                ShowLoadingState(true);
                cancellationTokenSource = new CancellationTokenSource();

                // Use the same mobile number to resend OTP
                var request = new VerifyCustomerRequest
                {
                    mobileNumber = mobileNumber
                };

                var apiService = EnhancedApiServiceContainer.Instance.ApiService;
                var response = await apiService.VerifyCustomer(request, cancellationTokenSource.Token);

                currentReferenceId = response.referenceId;
                otpResendAttempts++;

                LogDebug($"OTP resent successfully. Attempt: {otpResendAttempts}/{maxOtpResendAttempts}");

                ShowToast("OTP has been resent to your mobile number");

                // Restart the countdown
                StartOtpCountdown();

                // Clear the current OTP input
                currentOTP = "";
                UpdateOTPDisplay();

                ShowLoadingState(false);
            }
            catch (Exception ex)
            {
                ShowLoadingState(false);
                HandleApiError(ex, "Failed to resend OTP", parentOTPError);
            }
        }

        private void SaveAuthenticationResponse(CustomerVerificationResponse response)
        {
            if (!string.IsNullOrEmpty(response.access_token))
            {
                var otpResponse = new VerifyOTPResponse
                {
                    access_token = response.access_token,
                    refresh_token = response.refresh_token,
                    nbid = response.nbid,
                    status = response.status,
                    message = response.message,
                    timestamp = response.timestamp
                };

                SevaIdDataManager.SaveSevaIdData(otpResponse);

                var authProvider = EnhancedApiServiceContainer.Instance.AuthProvider;
                authProvider?.UpdateTokens(response.access_token, response.refresh_token);
            }
        }

        private void SaveAuthenticationResponse(VerifyOTPResponse response)
        {
            SevaIdDataManager.SaveSevaIdData(response);

            var authProvider = EnhancedApiServiceContainer.Instance.AuthProvider;
            authProvider?.UpdateTokens(response.access_token, response.refresh_token);
        }

        #endregion

        #region OTP Timer Management

        private void StartOtpCountdown()
        {
            otpResendTimer = otpResendCooldown;
            canResendOtp = false;
            UpdateResendButton();
        }

        private void HandleOtpResendTimer()
        {
            if (otpResendTimer > 0 && currentState == SevaIdUIState.OTPVerification)
            {
                otpResendTimer -= Time.deltaTime;

                if (otpResendTimer <= 0)
                {
                    otpResendTimer = 0;
                    canResendOtp = true;
                }

                UpdateResendButton();
            }
        }

        // NEW: Update resend button UI based on timer
        private void UpdateResendButton()
        {
            if (btnResendOTP != null)
            {
                btnResendOTP.interactable = canResendOtp && otpResendAttempts < maxOtpResendAttempts;
            }

            if (txtResendTimer != null)
            {
                if (canResendOtp)
                {
                    if (otpResendAttempts >= maxOtpResendAttempts)
                        txtResendTimer.text = LocalizationManager.Instance.Service.Get("San_Exceed", (TextMeshProUGUI)txtResendTimer);
                    else
                        txtResendTimer.text = LocalizationManager.Instance.Service.Get("San_Resend", (TextMeshProUGUI)txtResendTimer);
                }
                else
                {
                    string value = LocalizationManager.Instance.Service.Get("San_Resend_in", (TextMeshProUGUI)txtResendTimer);
                    txtResendTimer.text = value.Replace("{0}", Mathf.CeilToInt(otpResendTimer).ToString()); //$"Resend in {Mathf.CeilToInt(otpResendTimer)}s";
                }
            }

        }

        #endregion

        #region Error Handling

        // NEW: Show error container
        private void ShowError(GameObject errorContainer)
        {
            if (errorContainer != null)
            {
                errorContainer.SetActive(true);
            }
        }

        // NEW: Hide error container
        private void HideError(GameObject errorContainer)
        {
            if (errorContainer != null)
            {
                errorContainer.SetActive(false);
            }
        }

        // NEW: Clear all error containers
        private void ClearAllErrors()
        {
            HideError(parentPhoneError);
            HideError(parentOTPError);
        }

        #endregion

        #region Helper Methods

        private void ShowSevaIdCreationPopup()
        {
            SetUIState(SevaIdUIState.CreationPrompt);
        }

        private bool ShouldShowSevaIdCreation(TriggerType triggerType)
        {
            if (triggerType == TriggerType.InAppPurchase)
                return true;

            if (SevaIdDataManager.IsSevaIdCreated())
                return false;

            return true;
        }

        private bool ValidateMobileNumber(string mobileNumber)
        {
            if (!IsValidMobileNumber(mobileNumber))
            {
                ShowError(parentPhoneError);
                ShowToast("Please enter a valid 10-digit mobile number");
                return false;
            }

            return true;
        }

        private bool IsValidMobileNumber(string mobileNumber)
        {
            if (string.IsNullOrEmpty(mobileNumber))
                return false;

            return mobileNumber.Length == 10 && long.TryParse(mobileNumber, out _);
        }

        private bool ValidateOtp(string otp)
        {
            if (string.IsNullOrEmpty(otp) || otp.Length != maxOtpLength)
            {
                ShowError(parentOTPError);
                ShowToast($"Please enter the complete {maxOtpLength}-digit OTP");
                return false;
            }

            if (!int.TryParse(otp, out _))
            {
                ShowError(parentOTPError);
                ShowToast("OTP must contain only numbers");
                return false;
            }

            return true;
        }

        private bool GetWhatsAppPreference()
        {
            bool phoneToggle = phoneWhatsAppToggle?.isOn ?? false;
            bool otpToggle = otpWhatsAppToggle?.isOn ?? false;
            return phoneToggle || otpToggle;
        }

        private string GenerateDefaultPlayerName()
        {
            string playfabId = SevaIdDataManager.GetPlayerSummary().PlayFabId;

            if (!string.IsNullOrEmpty(playfabId) && playfabId.Length >= 5)
            {
                string last5Digits = playfabId.Substring(playfabId.Length - 5);
                return $"DEVOTEE{last5Digits}";
            }
            else if (!string.IsNullOrEmpty(currentMobileNumber) && currentMobileNumber.Length >= 5)
            {
                string last5Digits = currentMobileNumber.Substring(currentMobileNumber.Length - 5);
                return $"DEVOTEE{last5Digits}";
            }
            else
            {
                return $"DEVOTEE{UnityEngine.Random.Range(10000, 99999)}";
            }
        }

        private void HandleAnonymousDonation()
        {
            LogDebug("Registering anonymous donation for IAP");
            ShowToast("Donation registered anonymously");
        }

        private void SetButtonInteractable(Button button, bool interactable)
        {
            if (button != null)
                button.interactable = interactable;
        }

        private void ShowLoadingState(bool isLoading)
        {
            SetButtonInteractable(btnPhoneContinue, !isLoading);
            SetButtonInteractable(btnOTPContinue, !isLoading);
            SetButtonInteractable(btnResendOTP, !isLoading && canResendOtp);
        }

        private void ShowToast(string message)
        {
            // Implement your toast/notification system here
        }

        private void CheckExistingSevaId()
        {
            if (SevaIdDataManager.IsSevaIdCreated())
            {
                LogDebug($"Existing Seva ID found: {SevaIdDataManager.GetPlayerSummary()}");
            }
            else
            {
                LogDebug("No existing Seva ID found");
            }
        }

        private string EncryptMobileNumber(string mobileNumber)
        {
            byte[] keyBytes = Encoding.UTF8.GetBytes(SECRET_KEY);
            byte[] ivBytes = Encoding.UTF8.GetBytes(IV);

            using (Aes aes = Aes.Create())
            {
                aes.KeySize = 128;
                aes.BlockSize = 128;
                aes.Key = keyBytes;
                aes.IV = ivBytes;
                aes.Mode = CipherMode.CBC;
                aes.Padding = PaddingMode.PKCS7;

                ICryptoTransform encryptor = aes.CreateEncryptor(aes.Key, aes.IV);
                byte[] plainBytes = Encoding.UTF8.GetBytes(mobileNumber);
                byte[] encryptedBytes = encryptor.TransformFinalBlock(plainBytes, 0, plainBytes.Length);

                return Convert.ToBase64String(encryptedBytes);
            }
        }

        private string EncryptOtp(string otp)
        {
            byte[] keyBytes = Encoding.UTF8.GetBytes(SECRET_KEY);
            byte[] ivBytes = Encoding.UTF8.GetBytes(IV);

            using (Aes aes = Aes.Create())
            {
                aes.KeySize = 128;
                aes.BlockSize = 128;
                aes.Key = keyBytes;
                aes.IV = ivBytes;
                aes.Mode = CipherMode.CBC;
                aes.Padding = PaddingMode.PKCS7;

                ICryptoTransform encryptor = aes.CreateEncryptor(aes.Key, aes.IV);
                byte[] plainBytes = Encoding.UTF8.GetBytes(otp);
                byte[] encryptedBytes = encryptor.TransformFinalBlock(plainBytes, 0, plainBytes.Length);

                return Convert.ToBase64String(encryptedBytes);
            }
        }

        private void HandleApiError(Exception ex, string context, GameObject errorContainer = null)
        {
            LogDebug($"{context}: {ex.Message}");

            string userMessage = "Something went wrong. Please try again.";

            if (ex is ApiException apiEx)
            {
                switch (apiEx.Type)
                {
                    case Nukebox.Games.API.Core.Models.Enums.ErrorType.Network:
                        userMessage = "Network error. Please check your connection.";
                        break;
                    case Nukebox.Games.API.Core.Models.Enums.ErrorType.Validation:
                        userMessage = "Please check your input and try again.";
                        break;
                    case Nukebox.Games.API.Core.Models.Enums.ErrorType.Authentication:
                        userMessage = "Authentication failed. Please try again.";
                        break;
                }
            }

            if (errorContainer != null)
                ShowError(errorContainer);

            ShowToast(userMessage);
        }

        private void LogDebug(string message)
        {
            if (enableDebugLogs)
            {
                // Debug.Log($"[SevaIdManager] {message}");
            }
        }

        #endregion
    }

    public enum SevaIdUIState
    {
        Hidden,
        CreationPrompt,
        MobileEntry,
        OTPVerification,
        Success
    }
}