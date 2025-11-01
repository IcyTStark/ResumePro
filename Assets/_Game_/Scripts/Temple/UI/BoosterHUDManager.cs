using UnityEngine;
using Utils.ServiceLocator;
using Utils.Signals;

public class BoosterHUDManager : MonoBehaviour
{
    [SerializeField] private GameObject aartiBoosterHUD;
    [SerializeField] private GameObject vipDarshanBoosterHUD;
    [SerializeField] private GameObject bhajanBoosterHUD;

    [SerializeField] private TempleBoosterManager templeBoosterManager;
    private BoosterHUDItem aartiHUDItem;
    private BoosterHUDItem vipDarshanHUDItem;
    private BoosterHUDItem bhajanHUDItem;
    private ISignalManager signalManager;

    private void Awake()
    {
        signalManager = ServiceLocator.GetService<ISignalManager>();
        ServiceLocator.RegisterService(this);
        SetDefaultState();
    }

    void Start()
    {
        templeBoosterManager = ServiceLocator.GetService<TempleBoosterManager>();

        aartiHUDItem = aartiBoosterHUD.GetComponent<BoosterHUDItem>();
        vipDarshanHUDItem = vipDarshanBoosterHUD.GetComponent<BoosterHUDItem>();
        bhajanHUDItem = bhajanBoosterHUD.GetComponent<BoosterHUDItem>();
    }

    private void OnEnable()
    {
        signalManager.AddListener<OnBoosterActivatedSignal>(OnBoosterActivated); 
        signalManager.AddListener<OnBoosterResumedSignal>(OnBoosterResumed); 
    }

    private void OnDisable()
    {
        signalManager.RemoveListener<OnBoosterActivatedSignal>(OnBoosterActivated);
        signalManager.RemoveListener<OnBoosterResumedSignal>(OnBoosterResumed);
    }

    private float updateInterval = 0.1f; // Update 10 times per second instead
    private float timeSinceUpdate = 0f;

    private void Update()
    {
        timeSinceUpdate += Time.deltaTime;
        if (timeSinceUpdate >= updateInterval)
        {
            timeSinceUpdate = 0f;
            UpdateBoosterTimers();
        }
    }

    private void UpdateBoosterTimers()
    {
        // Update Aarti timer
        if (aartiBoosterHUD.activeSelf)
        {
            float remainingTime = templeBoosterManager.GetAartiRemainingTime();
            float totalTime = templeBoosterManager.GetAartiTotalTime();
            aartiHUDItem.UpdateTimer(remainingTime, totalTime);
        }

        // Update VIP Darshan timer
        if (vipDarshanBoosterHUD.activeSelf)
        {
            float remainingTime = templeBoosterManager.GetVIPDarshanRemainingTime();
            float totalTime = templeBoosterManager.GetVIPDarshanTotalTime();
            vipDarshanHUDItem.UpdateTimer(remainingTime, totalTime);
        }

        // Update Bhajan timer
        if (bhajanBoosterHUD.activeSelf)
        {
            float remainingTime = templeBoosterManager.GetBhajanRemainingTime();
            float totalTime = templeBoosterManager.GetBhajanTotalTime();
            bhajanHUDItem.UpdateTimer(remainingTime, totalTime);
        }
    }

    private void SetDefaultState()
    {
        aartiBoosterHUD.SetActive(false);
        vipDarshanBoosterHUD.SetActive(false);
        bhajanBoosterHUD.SetActive(false);
    }

    private void OnBoosterActivated(OnBoosterActivatedSignal signal)
    {
        ShowBoosterHUD(signal.booster, false);
    }

    private void OnBoosterResumed(OnBoosterResumedSignal signal)
    {
        ShowBoosterHUD(signal.booster, true);
    }

    private void ShowBoosterHUD(IBooster booster, bool showWithContent)
    {      
        switch (booster)
        {
            case AartiBooster:
                aartiHUDItem ??= aartiBoosterHUD.GetComponent<BoosterHUDItem>();
                aartiHUDItem.Show(showWithContent);
                break;

            case VIPDarshanBooster:
                vipDarshanHUDItem ??= vipDarshanBoosterHUD.GetComponent<BoosterHUDItem>();
                vipDarshanHUDItem.Show(showWithContent);
                break;

            case BhajanBooster:
                bhajanHUDItem ??= bhajanBoosterHUD.GetComponent<BoosterHUDItem>();
                bhajanHUDItem.Show(showWithContent);
                break;
        }
    }


    public Vector3 GetAartiHudPos()
    {
        return aartiHUDItem.transform.position;
    }

    public void SetAarthiContent()
    {
        aartiHUDItem.Show(true);
    }

    public Vector3 GetVipHudPos()
    {
        return vipDarshanHUDItem.transform.position;
    }

    public void SetVipContent()
    {
        vipDarshanHUDItem.Show(true);
    }

    public Vector3 GetBhajanHudPos()
    {
        return bhajanHUDItem.transform.position;
    }

    public void SetBhajanContent()
    {
        bhajanHUDItem.Show(true);
    }
}