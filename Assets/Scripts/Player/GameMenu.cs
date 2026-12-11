using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class GameMenu : MonoBehaviour
{
    public GameObject MenuWindow;

    private InputAction toggleMenuAction;

    private void Awake()
    {
        toggleMenuAction = new InputAction("ToggleMenu", InputActionType.Button, "<Keyboard>/escape");
        toggleMenuAction.performed += OnToggleMenuPerformed;
    }

    private void Start()
    {
        if (MenuWindow != null)
        {
            MenuWindow.SetActive(false);
        }
        Time.timeScale = 1f;
    }

    private void OnEnable()
    {
        if (toggleMenuAction != null)
        {
            toggleMenuAction.Enable();
        }
    }

    private void OnDisable()
    {
        if (toggleMenuAction != null)
        {
            toggleMenuAction.Disable();
        }
    }

    private void OnDestroy()
    {
        if (toggleMenuAction != null)
        {
            toggleMenuAction.performed -= OnToggleMenuPerformed;
            toggleMenuAction.Dispose();
        }
    }

    private void OnToggleMenuPerformed(InputAction.CallbackContext context)
    {
        ToggleMenu();
    }

    public void ToggleMenu()
    {
        if (MenuWindow == null) return;

        bool nextState = !MenuWindow.activeSelf;
        MenuWindow.SetActive(nextState);
        Time.timeScale = nextState ? 0f : 1f;
    }

    // Continue 버튼
    public void Continue()
    {
        if (MenuWindow != null)
        {
            MenuWindow.SetActive(false);
        }
        Time.timeScale = 1f;
    }

    // Quit 버튼
    public void Quit()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}