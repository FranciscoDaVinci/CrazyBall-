using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public enum ControlMode
{
    Mobile = 0,
    Keyboard = 1
}

public class ControlManager : MonoBehaviour
{
    public static ControlManager Instance;

    [SerializeField] private GameObject joystickUI;

    public ControlMode CurrentMode { get; private set; }

    private const string ControlKey = "ControlMode";
    private const float UnselectedAlpha = 0.4f;

    private void Awake()
    {
        Instance = this;
        CurrentMode = (ControlMode)PlayerPrefs.GetInt(ControlKey, (int)ControlMode.Mobile);
    }

    private void Start()
    {
        Apply();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void Update()
    {
        if (CurrentMode != ControlMode.Keyboard || Time.timeScale <= 0f)
        {
            return;
        }

        if (Input.GetKeyDown(KeyCode.Space) && !Press("Jump"))
        {
            Press("Dash");
        }

        if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1))
        {
            Press("NormalSate");
        }
        else if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2))
        {
            Press("BounceState");
        }
        else if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3))
        {
            Press("SpikeState");
        }
    }

    private static bool Press(string buttonName)
    {
        foreach (Button button in FindObjectsOfType<Button>())
        {
            if (button.name == buttonName && button.interactable)
            {
                button.onClick.Invoke();
                return true;
            }
        }

        return false;
    }

    public void SetControlMode(ControlMode mode)
    {
        CurrentMode = mode;

        PlayerPrefs.SetInt(ControlKey, (int)mode);
        PlayerPrefs.Save();

        Apply();
    }

    private void Apply()
    {
        bool mobile = CurrentMode == ControlMode.Mobile;

        if (joystickUI != null)
        {
            joystickUI.SetActive(mobile);
        }

        if (EventSystem.current != null)
        {
            EventSystem.current.sendNavigationEvents = mobile;
        }

        MarkSelected(mobile ? nameof(SelectMobile) : nameof(SelectKeyboard));
    }

    private void MarkSelected(string selectedMethod)
    {
        foreach (Button button in FindObjectsOfType<Button>(true))
        {
            for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++)
            {
                if (button.onClick.GetPersistentTarget(i) != this)
                {
                    continue;
                }

                CanvasGroup group = button.GetComponent<CanvasGroup>();
                if (group == null)
                {
                    group = button.gameObject.AddComponent<CanvasGroup>();
                }

                group.alpha = button.onClick.GetPersistentMethodName(i) == selectedMethod ? 1f : UnselectedAlpha;
            }
        }
    }

    public void SelectMobile()
    {
        SetControlMode(ControlMode.Mobile);
    }

    public void SelectKeyboard()
    {
        SetControlMode(ControlMode.Keyboard);
    }
}
