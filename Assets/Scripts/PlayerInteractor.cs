using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Put this on the Player. Look at a food item (crosshair on it) and press E to pick it up.
// While carrying, press E near a free table snap point to put it down.
// The crosshair and the "Press E" prompt are built in code, so no Canvas is needed.
public class PlayerInteractor : MonoBehaviour
{
    [Header("Leave empty to find these automatically")]
    public GameManager gameManager;
    public Camera playerCamera;
    public Transform hand;           // created in front of the camera if empty
    public Vector3 handOffset = new Vector3(0.3f, -0.3f, 0.6f);   // where carried food sits, relative to the camera

    [Header("Tuning")]
    public float pickupRange = 3.5f;
    public bool aimAssist = true;    // also pick up things just next to the crosshair
    public float aimAssistAngle = 8f;
    public float snapRange = 3.5f;

    private DeliveryObject held;
    private Transform playerRoot;
    private Collider[] playerColliders;
    private readonly RaycastHit[] hitBuffer = new RaycastHit[32];

    private GameObject uiRoot;
    private Image crosshair;
    private TextMeshProUGUI promptText;

    void Start()
    {
        if (gameManager == null) gameManager = FindFirstObjectByType<GameManager>();
        if (playerCamera == null) playerCamera = GetComponentInChildren<Camera>();
        if (playerCamera == null) playerCamera = Camera.main;

        if (playerCamera == null)
        {
            Debug.LogError("PlayerInteractor: no camera found. Assign Player Camera.");
            enabled = false;
            return;
        }

        PlayerController pc = GetComponentInParent<PlayerController>();
        playerRoot = pc != null ? pc.transform : transform;
        playerColliders = playerRoot.GetComponentsInChildren<Collider>();

        if (hand == null)
        {
            GameObject h = new GameObject("Hand");
            h.transform.SetParent(playerCamera.transform, false);
            h.transform.localPosition = handOffset;
            hand = h.transform;
        }

        BuildUI();
    }

    void OnDestroy()
    {
        if (uiRoot != null) Destroy(uiRoot);
    }

    void Update()
    {
        bool playing = gameManager == null || (gameManager.isPlaying && !gameManager.isPaused);
        uiRoot.SetActive(playing);
        if (!playing) return;

        // GoalZone/HazardZone can reset a delivery out of our hands
        if (held != null && !held.IsHeld)
            held = null;

        DeliveryObject target = null;
        TableSnapPoint snap = null;

        if (held == null)
            target = FindTarget();
        else
            snap = TableSnapPoint.FindNearestFree(playerCamera.transform.position, snapRange, held.Type);

        // Prompt + crosshair color
        string prompt = "";
        if (target != null) prompt = "Press E to pick up";
        else if (snap != null) prompt = "Press E to deliver";
        else if (held != null && held.Type != FoodType.None)
            prompt = "Take the " + held.Type.ToString().ToLower() + " to " + FoodTypeInfo.Destination(held.Type);

        promptText.text = prompt;
        crosshair.color = (target != null || snap != null) ? new Color(0.4f, 1f, 0.4f) : Color.white;

        if (Keyboard.current == null || !Keyboard.current.eKey.wasPressedThisFrame) return;

        if (held == null)
        {
            if (target != null)
            {
                target.PickUp(hand, playerColliders);
                held = target;
            }
            else
            {
                Debug.Log("PlayerInteractor: E pressed but nothing targeted. DeliveryObjects in scene: " + DeliveryObject.All.Count);
            }
        }
        else
        {
            if (snap != null)
            {
                FoodType type = held.Type;

                held.SnapTo(snap);   // locks it on the table
                held = null;

                if (gameManager != null)
                    gameManager.DeliverOrder(type);   // placing it in the right spot is the delivery
            }
            else
            {
                Debug.Log("PlayerInteractor: E pressed but no free TableSnapPoint within range. Snap points in scene: " + TableSnapPoint.All.Count);
            }
        }
    }

    DeliveryObject FindTarget()
    {
        Transform cam = playerCamera.transform;
        Ray ray = new Ray(cam.position, cam.forward);

        // 1) Straight line from the crosshair. Solid objects in the way block it; trigger zones don't.
        int count = Physics.RaycastNonAlloc(ray, hitBuffer, pickupRange, ~0, QueryTriggerInteraction.Collide);

        float foodDist = float.MaxValue;
        float blockDist = float.MaxValue;
        DeliveryObject foodHit = null;

        for (int i = 0; i < count; i++)
        {
            Collider c = hitBuffer[i].collider;
            float d = hitBuffer[i].distance;

            if (c.transform.IsChildOf(playerRoot)) continue;   // ourselves (and anything we carry)

            DeliveryObject item = c.GetComponentInParent<DeliveryObject>();
            if (item != null)
            {
                if (!item.IsHeld && !item.IsDelivered && d < foodDist)
                {
                    foodDist = d;
                    foodHit = item;
                }
            }
            else if (!c.isTrigger && d < blockDist)
            {
                blockDist = d;
            }
        }

        if (foodHit != null && foodDist <= blockDist)
            return foodHit;

        // 2) Aim assist: anything close to the crosshair, in case the ray just misses a small item
        if (!aimAssist) return null;

        DeliveryObject best = null;
        float bestAngle = aimAssistAngle;

        foreach (DeliveryObject item in DeliveryObject.All)
        {
            if (item.IsHeld || item.IsDelivered) continue;

            Vector3 to = item.AimPoint - cam.position;
            if (to.magnitude > pickupRange) continue;

            float angle = Vector3.Angle(cam.forward, to);
            if (angle < bestAngle)
            {
                bestAngle = angle;
                best = item;
            }
        }

        return best;
    }

    // ---------- Crosshair and prompt, built in code ----------

    void BuildUI()
    {
        uiRoot = new GameObject("InteractUI");

        Canvas canvas = uiRoot.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;   // below the win/lose screen (100)

        CanvasScaler scaler = uiRoot.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        // Black outline square behind a smaller square dot
        MakeSquare("CrosshairOutline", Color.black, 14);
        crosshair = MakeSquare("Crosshair", Color.white, 8);

        GameObject textObj = new GameObject("Prompt", typeof(RectTransform));
        textObj.transform.SetParent(uiRoot.transform, false);

        RectTransform rt = textObj.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(0, -70);
        rt.sizeDelta = new Vector2(900, 60);

        promptText = textObj.AddComponent<TextMeshProUGUI>();
        promptText.fontSize = 38;
        promptText.color = Color.white;
        promptText.fontStyle = FontStyles.Bold;
        promptText.alignment = TextAlignmentOptions.Center;
        promptText.outlineWidth = 0.25f;
        promptText.outlineColor = Color.black;
        promptText.raycastTarget = false;
    }

    Image MakeSquare(string objName, Color color, float size)
    {
        GameObject obj = new GameObject(objName, typeof(RectTransform), typeof(Image));
        obj.transform.SetParent(uiRoot.transform, false);

        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = new Vector2(size, size);

        Image img = obj.GetComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }
}
