using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TutorialManager : MonoBehaviour
{
    public static TutorialManager Instance;

    [Header("UI")]
    [SerializeField] GameObject tutorialPanel;
    [SerializeField] TMP_Text tutorialText;

    [Header("Mensajes")]
    [TextArea] public string moveMessage;
    [TextArea] public string jumpMessage;
    [TextArea] public string stateMessage;
    [TextArea] public string dashMessage;
    [TextArea] public string finishMessage;

    private int currentStep = 0;

    private bool bounceSelected = false;

    private bool waitingMove = false;

    private bool changingStep = false;

    private bool tutorialFinished = false;
    private Coroutine _appearCo;
    private Coroutine _panelCo;
    private Vector2 _textBasePos;
    private bool _textBasePosCached;
    private Image _panelBg;
    private float _panelBgAlpha = 0.235f;
    private Vector3 _panelBaseScale = Vector3.one;

    [Header("Appear anim")]
    [SerializeField] float appearDuration = 0.35f;
    [SerializeField] float appearSlide = 24f;

    private void Awake()
    {
        Instance = this;

        if (tutorialPanel != null)
        {
            _panelBg = tutorialPanel.GetComponent<Image>();
            _panelBaseScale = tutorialPanel.transform.localScale;
            if (_panelBg != null)
                _panelBgAlpha = _panelBg.color.a;
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public bool CanUseJoystick()
    {
        return currentStep == 0 || currentStep == 4;
    }

    private void Start()
    {
        if (tutorialPanel != null && !tutorialPanel.activeSelf)
            tutorialPanel.SetActive(true);

        if (_panelCo != null)
            StopCoroutine(_panelCo);
        _panelCo = StartCoroutine(AnimatePanel(true));

        ShowCurrentStep();
    }

    void ShowCurrentStep()
    {
        string msg = null;
        switch (currentStep)
        {
            case 0:
                msg = moveMessage;
                break;

            case 1:
                msg = jumpMessage;
                break;

            case 2:
                msg = stateMessage;
                break;

            case 3:
                msg = dashMessage;
                break;

            case 4:
                msg = finishMessage;
                break;

            default:
                break;
        }

        if (msg == null)
            return;

        if (_appearCo != null)
            StopCoroutine(_appearCo);

        _appearCo = StartCoroutine(AppearStepText(msg));

        if (currentStep == 4)
            StartCoroutine(HideTutorialAfterDelay());
    }

    private IEnumerator AppearStepText(string msg)
    {
        if (tutorialText == null)
            yield break;

        var rt = tutorialText.rectTransform;
        if (!_textBasePosCached)
        {
            _textBasePos = rt.anchoredPosition;
            _textBasePosCached = true;
        }

        tutorialText.text = msg;
        tutorialText.color = Color.white;
        tutorialText.alpha = 0f;
        rt.anchoredPosition = _textBasePos + Vector2.down * appearSlide;
        tutorialText.transform.localScale = Vector3.one * 0.96f;

        float t = 0f;
        float dur = Mathf.Max(0.05f, appearDuration);
        while (t < dur)
        {
            t += Time.unscaledDeltaTime;
            float u = Mathf.SmoothStep(0f, 1f, t / dur);
            tutorialText.alpha = u;
            rt.anchoredPosition = Vector2.Lerp(_textBasePos + Vector2.down * appearSlide, _textBasePos, u);
            tutorialText.transform.localScale = Vector3.Lerp(Vector3.one * 0.96f, Vector3.one, u);
            yield return null;
        }

        tutorialText.alpha = 1f;
        tutorialText.color = Color.white;
        rt.anchoredPosition = _textBasePos;
        tutorialText.transform.localScale = Vector3.one;
        _appearCo = null;
    }

    private IEnumerator AnimatePanel(bool show)
    {
        if (tutorialPanel == null)
            yield break;

        if (show && !tutorialPanel.activeSelf)
            tutorialPanel.SetActive(true);

        float fromA = show ? 0f : (_panelBg != null ? _panelBg.color.a : _panelBgAlpha);
        float toA = show ? _panelBgAlpha : 0f;
        Vector3 fromScale = show ? Vector3.Scale(_panelBaseScale, new Vector3(1f, 0.85f, 1f)) : _panelBaseScale;
        Vector3 toScale = show ? _panelBaseScale : Vector3.Scale(_panelBaseScale, new Vector3(1f, 0.85f, 1f));

        float t = 0f;
        float dur = Mathf.Max(0.05f, appearDuration);
        while (t < dur)
        {
            t += Time.unscaledDeltaTime;
            float u = Mathf.SmoothStep(0f, 1f, t / dur);

            if (_panelBg != null)
            {
                Color c = _panelBg.color;
                c.a = Mathf.Lerp(fromA, toA, u);
                _panelBg.color = c;
            }

            tutorialPanel.transform.localScale = Vector3.Lerp(fromScale, toScale, u);

            if (!show && tutorialText != null)
                tutorialText.alpha = Mathf.Lerp(1f, 0f, u);

            yield return null;
        }

        if (_panelBg != null)
        {
            Color c = _panelBg.color;
            c.a = toA;
            _panelBg.color = c;
        }

        tutorialPanel.transform.localScale = toScale;

        if (!show)
        {
            if (tutorialText != null)
                tutorialText.alpha = 0f;
            tutorialPanel.SetActive(false);
            tutorialPanel.transform.localScale = _panelBaseScale;
        }

        _panelCo = null;
    }

    public void CompleteMove()
    {
        if (currentStep != 0 || waitingMove)
            return;

        waitingMove = true;
        StartCoroutine(CompleteMoveDelay());
    }

    public void CompleteJump()
    {
        if (currentStep != 2)
            return;

        if (!bounceSelected)
            return;

        bounceSelected = false;

        NextStep();

    }

    public void CompleteBounce()
    {
        if (currentStep != 2)
            return;

        bounceSelected = true;
    }

    public void CompleteSpike()
    {
        if (currentStep != 3)
            return;

        NextStep();

    }

    public void CompleteState()
    {
        if (currentStep == 2)
        {
            NextStep();

        }
    }

    public void CompleteDash()
    {
        if (currentStep != 1)
            return;

        NextStep();

    }

    public void CompleteFinish()
    {
        if (currentStep != 4)
            return;

        tutorialFinished = true;

        Debug.Log("TUTORIAL TERMINADO");

        StartCoroutine(HideTutorialAfterDelay());
    }

    public int GetCurrentStep()
    {
        return currentStep;
    }

    private void NextStep()
    {
        if (changingStep)
            return;

        changingStep = true;

        currentStep++;

        if (currentStep >= 5)
        {
            tutorialFinished = true;
        }
        else
        {
            ShowCurrentStep();
        }

        changingStep = false;
    }

    private IEnumerator HideTutorialAfterDelay()
    {
        yield return new WaitForSeconds(3f);

        if (_appearCo != null)
        {
            StopCoroutine(_appearCo);
            _appearCo = null;
        }

        if (_panelCo != null)
            StopCoroutine(_panelCo);

        _panelCo = StartCoroutine(AnimatePanel(false));
    }

    private IEnumerator CompleteMoveDelay()
    {
        yield return new WaitForSeconds(2f);

        waitingMove = false;
        NextStep();
    }

    public bool CanUseDash()
    {
        if (tutorialFinished)
            return true;

        return currentStep >= 1;
    }

    /// <summary>Paso 2 (dash): impulso fijo en +Z, sin mirar input ni cámara.</summary>
    public bool ForceDashWorldForward()
    {
        return !tutorialFinished && currentStep == 1;
    }

    public bool CanChangeBall()
    {
        if (tutorialFinished)
            return true;

        return currentStep >= 2;
    }

    public bool CanJump()
    {
        if (tutorialFinished)
            return true;

        return currentStep >= 3 || (currentStep == 2 && bounceSelected);
    }

    public bool CanUseSpike()
    {
        return currentStep >= 3;
    }

}
