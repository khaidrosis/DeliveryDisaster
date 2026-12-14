using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

// All UI (top-left HUD, pause menu, win/lose screen) is built in code,
// so this works with no Canvas in the scene.
public class GameManager : MonoBehaviour
{
    public int targetScore = 3;
    public int startingAttempts = 3;
    public float timeLimit = 60f;   // seconds; the game is lost when this hits 0

    private int currentScore = 0;
    private int currentAttempts;

    public bool isPlaying = true;
    public bool isPaused = false;

    private Canvas canvas;
    private TextMeshProUGUI deliveriesText;
    private TextMeshProUGUI attemptsText;
    private TextMeshProUGUI timerText;
    private GameObject pauseMenu;
    private float timeLeft;

    // Screen flash
    public float flashDuration = 0.5f;   // how long the fade takes, in seconds
    public float flashStrength = 0.45f;  // starting opacity, 0 to 1
    private Image flashImage;
    private Coroutine flashRoutine;

    // The order menu shown top left. Each one is checked off when delivered to the right spot.
    private readonly FoodType[] orders = { FoodType.Burger, FoodType.Donut, FoodType.Milk };
    private string[] orderLabels;
    private bool[] orderDone;
    private TextMeshProUGUI[] orderTexts;

    void Start()
    {
        currentAttempts = startingAttempts;
        timeLeft = timeLimit;
        orderDone = new bool[orders.Length];

        // e.g. "Deliver the burger to the table with one person"
        orderLabels = new string[orders.Length];
        for (int i = 0; i < orders.Length; i++)
            orderLabels[i] = "Deliver the " + orders[i].ToString().ToLower() + " to " + FoodTypeInfo.Destination(orders[i]);

        Time.timeScale = 1f;

        BuildCanvas();
        BuildHUD();
        BuildPauseMenu();
        BuildFlash();
        UpdateUI();
    }

    void Update()
    {
        // Escape opens/closes the pause menu (not once the game is over)
        if (isPlaying && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (isPaused) ResumeGame();
            else PauseGame();
        }

        if (!isPlaying || isPaused) return;

        timeLeft -= Time.deltaTime;

        if (timeLeft <= 0f)
        {
            timeLeft = 0f;
            UpdateTimerText();
            EndGame("TIME'S UP!", new Color(0.95f, 0.3f, 0.3f));
            return;
        }

        UpdateTimerText();
    }

    void UpdateTimerText()
    {
        int seconds = Mathf.CeilToInt(timeLeft);
        timerText.text = "Time: " + seconds;

        // Turn red for the last 10 seconds
        timerText.color = seconds <= 10 ? new Color(1f, 0.3f, 0.3f) : Color.white;
    }

    public void AddScore()
    {
        if (!isPlaying)
            return;

        currentScore++;

        UpdateUI();

        if (currentScore >= targetScore)
        {
            WinGame();
        }

        Flash(Color.green);   // after WinGame, so it shows over the win screen too
    }

    // Called when food is placed in the right spot
    public void DeliverOrder(FoodType type)
    {
        if (!isPlaying)
            return;

        int i = System.Array.IndexOf(orders, type);
        if (i >= 0)
        {
            orderDone[i] = true;
            RefreshOrders();
        }

        AddScore();
    }

    void RefreshOrders()
    {
        for (int i = 0; i < orders.Length; i++)
        {
            if (orderDone[i])
            {
                orderTexts[i].text = "[X] " + orderLabels[i];
                orderTexts[i].color = new Color(0.45f, 1f, 0.5f);
                orderTexts[i].fontStyle = FontStyles.Strikethrough;
            }
            else
            {
                orderTexts[i].text = "[  ] " + orderLabels[i];
                orderTexts[i].color = Color.white;
                orderTexts[i].fontStyle = FontStyles.Normal;
            }
        }
    }

    public void LoseAttempt()
    {
        if (!isPlaying)
            return;

        currentAttempts--;

        UpdateUI();

        if (currentAttempts <= 0)
        {
            LoseGame();
        }

        Flash(Color.red);
    }

    void UpdateUI()
    {
        deliveriesText.text = "Deliveries: " + currentScore + " / " + targetScore;
        attemptsText.text = "Attempts: " + currentAttempts;
    }

    void WinGame()
    {
        EndGame("YOU WIN!", new Color(0.35f, 0.9f, 0.4f));
    }

    void LoseGame()
    {
        EndGame("GAME OVER", new Color(0.95f, 0.3f, 0.3f));
    }

    void EndGame(string title, Color titleColor)
    {
        isPlaying = false;

        // Free the mouse so the button can be clicked
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        BuildEndScreen(title, titleColor);
    }

    // ---------- Screen flash ----------

    void Flash(Color color)
    {
        if (flashRoutine != null) StopCoroutine(flashRoutine);
        flashRoutine = StartCoroutine(FadeFlash(color));
    }

    IEnumerator FadeFlash(Color color)
    {
        flashImage.transform.SetAsLastSibling();   // draw on top of everything else

        for (float t = 0f; t < flashDuration; t += Time.unscaledDeltaTime)
        {
            color.a = Mathf.Lerp(flashStrength, 0f, t / flashDuration);
            flashImage.color = color;
            yield return null;
        }

        flashImage.color = Color.clear;
    }

    // ---------- Pause ----------

    public void PauseGame()
    {
        if (!isPlaying) return;

        isPaused = true;
        Time.timeScale = 0f;
        pauseMenu.SetActive(true);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void ResumeGame()
    {
        isPaused = false;
        Time.timeScale = 1f;
        pauseMenu.SetActive(false);

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    // Reloads the scene, which resets everything
    public void RestartGame()
    {
        Time.timeScale = 1f;   // must be reset or the reloaded game starts frozen
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    // ---------- UI built in code ----------

    void BuildCanvas()
    {
        EnsureEventSystem();

        GameObject canvasObj = new GameObject("GameUI");
        canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        canvasObj.AddComponent<GraphicRaycaster>();
    }

    void BuildHUD()
    {
        Vector2 topLeft = new Vector2(0f, 1f);
        Vector2 topCenter = new Vector2(0.5f, 1f);

        deliveriesText = MakeText(canvas.transform, "DeliveriesText", "", 52, Color.white,
            topLeft, topLeft, new Vector2(40, -30), new Vector2(900, 70),
            FontStyles.Bold, TextAlignmentOptions.TopLeft, true);

        attemptsText = MakeText(canvas.transform, "AttemptsText", "", 38, Color.white,
            topLeft, topLeft, new Vector2(40, -100), new Vector2(900, 55),
            FontStyles.Normal, TextAlignmentOptions.TopLeft, true);

        timerText = MakeText(canvas.transform, "TimerText", "", 64, Color.white,
            topCenter, topCenter, new Vector2(0, -30), new Vector2(500, 80),
            FontStyles.Bold, TextAlignmentOptions.Top, true);

        // Order menu
        MakeText(canvas.transform, "OrdersHeader", "ORDERS", 38,
            new Color(1f, 0.92f, 0.5f),
            topLeft, topLeft, new Vector2(40, -155), new Vector2(900, 50),
            FontStyles.Bold, TextAlignmentOptions.TopLeft, true);

        orderTexts = new TextMeshProUGUI[orders.Length];
        for (int i = 0; i < orders.Length; i++)
        {
            orderTexts[i] = MakeText(canvas.transform, "Order" + i, "", 32, Color.white,
                topLeft, topLeft, new Vector2(40, -205 - i * 45), new Vector2(1300, 45),
                FontStyles.Normal, TextAlignmentOptions.TopLeft, true);
        }
        RefreshOrders();

        MakeText(canvas.transform, "HazardHint", "Avoid the hazards!", 30,
            new Color(1f, 0.45f, 0.4f),
            topLeft, topLeft, new Vector2(40, -205 - orders.Length * 45 - 10), new Vector2(900, 45),
            FontStyles.Normal, TextAlignmentOptions.TopLeft, true);
    }

    void BuildFlash()
    {
        GameObject obj = new GameObject("Flash", typeof(RectTransform), typeof(Image));
        obj.transform.SetParent(canvas.transform, false);
        Stretch(obj.GetComponent<RectTransform>());

        flashImage = obj.GetComponent<Image>();
        flashImage.color = Color.clear;
        flashImage.raycastTarget = false;   // never blocks the buttons
    }

    void BuildPauseMenu()
    {
        Vector2 center = new Vector2(0.5f, 0.5f);

        pauseMenu = new GameObject("PauseMenu", typeof(RectTransform));
        pauseMenu.transform.SetParent(canvas.transform, false);
        Stretch(pauseMenu.GetComponent<RectTransform>());

        GameObject dim = new GameObject("Dim", typeof(RectTransform), typeof(Image));
        dim.transform.SetParent(pauseMenu.transform, false);
        Stretch(dim.GetComponent<RectTransform>());
        dim.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.7f);

        MakeText(pauseMenu.transform, "Title", "PAUSED", 120, Color.white,
            center, center, new Vector2(0, 170), new Vector2(1400, 160),
            FontStyles.Bold, TextAlignmentOptions.Center);

        MakeButton(pauseMenu.transform, "ContinueButton", "Continue", new Vector2(0, 10), ResumeGame);
        MakeButton(pauseMenu.transform, "RestartButton", "Restart", new Vector2(0, -140), RestartGame);

        pauseMenu.SetActive(false);
    }

    void BuildEndScreen(string title, Color titleColor)
    {
        Vector2 center = new Vector2(0.5f, 0.5f);

        // Dark overlay over the whole screen
        GameObject dim = new GameObject("Dim", typeof(RectTransform), typeof(Image));
        dim.transform.SetParent(canvas.transform, false);
        Stretch(dim.GetComponent<RectTransform>());
        dim.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.75f);

        MakeText(canvas.transform, "Title", title, 130, titleColor,
            center, center, new Vector2(0, 150), new Vector2(1400, 180),
            FontStyles.Bold, TextAlignmentOptions.Center);

        MakeText(canvas.transform, "Summary",
            "Deliveries: " + currentScore + " / " + targetScore, 50, Color.white,
            center, center, new Vector2(0, 30), new Vector2(1000, 80),
            FontStyles.Normal, TextAlignmentOptions.Center);

        MakeButton(canvas.transform, "TryAgainButton", "Try Again", new Vector2(0, -130), RestartGame);
    }

    void MakeButton(Transform parent, string objName, string label, Vector2 pos, UnityEngine.Events.UnityAction onClick)
    {
        Vector2 center = new Vector2(0.5f, 0.5f);

        GameObject btnObj = new GameObject(objName, typeof(RectTransform), typeof(Image), typeof(Button));
        btnObj.transform.SetParent(parent, false);

        RectTransform btnRect = btnObj.GetComponent<RectTransform>();
        btnRect.anchorMin = btnRect.anchorMax = center;
        btnRect.pivot = center;
        btnRect.anchoredPosition = pos;
        btnRect.sizeDelta = new Vector2(440, 120);

        Image btnImage = btnObj.GetComponent<Image>();
        btnImage.color = Color.white;

        Button button = btnObj.GetComponent<Button>();
        button.targetGraphic = btnImage;

        ColorBlock colors = button.colors;
        colors.normalColor = new Color(0.2f, 0.55f, 0.9f);
        colors.highlightedColor = new Color(0.35f, 0.7f, 1f);
        colors.pressedColor = new Color(0.12f, 0.35f, 0.65f);
        colors.selectedColor = colors.normalColor;
        button.colors = colors;

        button.onClick.AddListener(onClick);

        TextMeshProUGUI text = MakeText(btnObj.transform, "Label", label, 56, Color.white,
            Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
            FontStyles.Bold, TextAlignmentOptions.Center);
        Stretch(text.rectTransform);
    }

    TextMeshProUGUI MakeText(Transform parent, string objName, string text, float size, Color color,
                             Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 boxSize,
                             FontStyles style, TextAlignmentOptions align, bool outline = false)
    {
        GameObject obj = new GameObject(objName, typeof(RectTransform));
        obj.transform.SetParent(parent, false);

        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = boxSize;

        TextMeshProUGUI tmp = obj.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = size;
        tmp.color = color;
        tmp.fontStyle = style;
        tmp.alignment = align;
        tmp.raycastTarget = false;   // text never blocks the button click

        if (outline)
        {
            tmp.outlineWidth = 0.25f;
            tmp.outlineColor = Color.black;
        }

        return tmp;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    // Buttons need an EventSystem using the new Input System module
    void EnsureEventSystem()
    {
        EventSystem es = FindFirstObjectByType<EventSystem>();

        if (es == null)
        {
            GameObject esObj = new GameObject("EventSystem");
            es = esObj.AddComponent<EventSystem>();
        }

        StandaloneInputModule oldModule = es.GetComponent<StandaloneInputModule>();
        if (oldModule != null)
            Destroy(oldModule);

        if (es.GetComponent<InputSystemUIInputModule>() == null)
            es.gameObject.AddComponent<InputSystemUIInputModule>();
    }
}