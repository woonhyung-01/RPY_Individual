using System;
using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(-100)]
public class GoldManager : MonoBehaviour
{
    public static GoldManager Instance { get; private set; }

    public int Gold { get; private set; }

    public event Action<int> OnGoldChanged;

    private const string GoldKey = "TotalGold";

#if UNITY_EDITOR
    private InputAction addGoldAction;
    private InputAction resetGoldAction;
#endif

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        Gold = PlayerPrefs.GetInt(GoldKey, 0);

#if UNITY_EDITOR
        InitializeDebugActions();
#endif
    }

#if UNITY_EDITOR
    private void InitializeDebugActions()
    {
        addGoldAction = new InputAction("AddGoldDebug", InputActionType.Button, "<Keyboard>/f4");
        addGoldAction.performed += OnAddGoldPerformed;

        resetGoldAction = new InputAction("ResetGoldDebug", InputActionType.Button, "<Keyboard>/f5");
        resetGoldAction.performed += OnResetGoldPerformed;
    }

    private void OnEnable()
    {
        addGoldAction?.Enable();
        resetGoldAction?.Enable();
    }

    private void OnDisable()
    {
        addGoldAction?.Disable();
        resetGoldAction?.Disable();
    }

    private void OnAddGoldPerformed(InputAction.CallbackContext context)
    {
        AddGold(1000);
    }

    private void OnResetGoldPerformed(InputAction.CallbackContext context)
    {
        Gold = 0;
        SaveGold();
        OnGoldChanged?.Invoke(Gold);
    }
#endif

    public void AddGold(int amount)
    {
        if (amount <= 0) return;

        Gold += amount;

        SaveGold();

        OnGoldChanged?.Invoke(Gold);
    }

    public bool SpendGold(int amount)
    {
        if (amount <= 0 || Gold < amount) return false;

        Gold -= amount;

        SaveGold();

        OnGoldChanged?.Invoke(Gold);

        return true;
    }

    private void SaveGold()
    {
        PlayerPrefs.SetInt(GoldKey, Gold);
        PlayerPrefs.Save();
    }

    private void OnDestroy()
    {
#if UNITY_EDITOR
        if (addGoldAction != null)
        {
            addGoldAction.performed -= OnAddGoldPerformed;
            addGoldAction.Dispose();
        }

        if (resetGoldAction != null)
        {
            resetGoldAction.performed -= OnResetGoldPerformed;
            resetGoldAction.Dispose();
        }
#endif

        if (Instance == this)
        {
            Instance = null;
        }
    }
}