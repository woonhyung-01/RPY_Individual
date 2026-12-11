using UnityEngine;
using UnityEngine.InputSystem;

public class DebugManager : MonoBehaviour
{
#if UNITY_EDITOR

    public static DebugManager Instance { get; private set; }

    public bool godMode;
    public bool oneHitMode;

    [SerializeField] private WeaponController[] weapons;

    private InputAction godModeAction;
    private InputAction oneHitModeAction;
    private InputAction evolveAllAction;

    private void Awake()
    {
        Instance = this;
        InitializeDebugActions();
    }

    private void OnEnable()
    {
        godModeAction?.Enable();
        oneHitModeAction?.Enable();
        evolveAllAction?.Enable();
    }

    private void OnDisable()
    {
        godModeAction?.Disable();
        oneHitModeAction?.Disable();
        evolveAllAction?.Disable();
    }

    private void InitializeDebugActions()
    {
        godModeAction = new InputAction("GodMode", InputActionType.Button, "<Keyboard>/f1");
        godModeAction.performed += OnGodModePerformed;

        oneHitModeAction = new InputAction("OneHitMode", InputActionType.Button, "<Keyboard>/f2");
        oneHitModeAction.performed += OnOneHitModePerformed;

        evolveAllAction = new InputAction("EvolveAll", InputActionType.Button, "<Keyboard>/f3");
        evolveAllAction.performed += OnEvolveAllPerformed;
    }

    private void OnGodModePerformed(InputAction.CallbackContext context)
    {
        godMode = !godMode;
        Debug.Log($"무적 모드: {godMode}");
    }

    private void OnOneHitModePerformed(InputAction.CallbackContext context)
    {
        oneHitMode = !oneHitMode;
        Debug.Log($"한방 모드: {oneHitMode}");
    }

    private void OnEvolveAllPerformed(InputAction.CallbackContext context)
    {
        EvolveAllWeapons();
    }

    private void EvolveAllWeapons()
    {
        if (weapons == null) return;

        foreach (WeaponController weapon in weapons)
        {
            if (weapon == null) continue;

            weapon.DebugEvolve();
            Debug.Log($"{weapon.upgradeName} 진화 상태: {weapon.IsEvolved}");
        }
    }

    private void OnDestroy()
    {
        if (godModeAction != null)
        {
            godModeAction.performed -= OnGodModePerformed;
            godModeAction.Dispose();
        }

        if (oneHitModeAction != null)
        {
            oneHitModeAction.performed -= OnOneHitModePerformed;
            oneHitModeAction.Dispose();
        }

        if (evolveAllAction != null)
        {
            evolveAllAction.performed -= OnEvolveAllPerformed;
            evolveAllAction.Dispose();
        }

        if (Instance == this)
        {
            Instance = null;
        }
    }

#endif
}