using System.Collections.Generic;
using UnityEngine;

// A food item the player carries to the goal.
// There is NO automatic pickup here. PlayerInteractor calls PickUp() when you press E.
[RequireComponent(typeof(Rigidbody))]
public class DeliveryObject : MonoBehaviour
{
    public static readonly List<DeliveryObject> All = new List<DeliveryObject>();

    // Optional. If empty, the item resets to where it started.
    public Transform resetPoint;

    [Tooltip("Leave as None to work it out from the object's name (burger / donut / milk).")]
    public FoodType foodType = FoodType.None;
    public FoodType Type => foodType;

    private Rigidbody rb;
    private Collider[] cols;
    private RigidbodyInterpolation startInterpolation;
    private Vector3 startPos;
    private Quaternion startRot;

    private bool isHeld = false;
    private bool isDelivered = false;
    private bool ignoringPlayer = false;
    private TableSnapPoint currentSnap;

    // Goal/Hazard zones check this so one delivery can only count once
    public bool IsHeld => isHeld;
    public bool IsSnapped => currentSnap != null;

    // True once it has been placed on the table. Delivered items can't be picked up again.
    public bool IsDelivered => isDelivered;

    // Middle of the object, used for aim assist
    public Vector3 AimPoint
    {
        get
        {
            if (cols != null && cols.Length > 0 && cols[0] != null)
                return cols[0].bounds.center;
            return transform.position;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ClearStatics()
    {
        All.Clear();
    }

    void Awake()
    {
        rb = GetComponent<Rigidbody>();

        if (foodType == FoodType.None)
            foodType = FoodTypeInfo.FromName(name);
        if (foodType == FoodType.None)
            Debug.LogWarning("DeliveryObject: can't tell what " + name + " is. Name it burger/donut/milk or set Food Type.");

        cols = GetComponentsInChildren<Collider>();
        startInterpolation = rb.interpolation;
        startPos = transform.position;
        startRot = transform.rotation;
    }

    void OnEnable()
    {
        All.Add(this);
    }

    void OnDisable()
    {
        All.Remove(this);
    }

    void OnDestroy()
    {
        ReleaseSnap();
    }

    // Called by PlayerInteractor when you press E on this item
    public void PickUp(Transform hand, Collider[] playerColliders)
    {
        if (isHeld || isDelivered) return;

        ReleaseSnap();
        IgnorePlayer(playerColliders);

        isHeld = true;

        rb.isKinematic = true;
        rb.useGravity = false;
        rb.interpolation = RigidbodyInterpolation.None;   // avoids jitter while parented to the camera

        transform.SetParent(hand, false);
        transform.localPosition = Vector3.zero;
        transform.localRotation = Quaternion.identity;
    }

    // Called by PlayerInteractor when you press E near a free table snap point
    public void SnapTo(TableSnapPoint snap)
    {
        if (snap == null || !snap.IsFree) return;

        transform.SetParent(null, true);
        isHeld = false;
        isDelivered = true;

        rb.isKinematic = true;
        rb.useGravity = false;

        currentSnap = snap;
        snap.Occupant = this;

        transform.SetPositionAndRotation(snap.transform.position, snap.transform.rotation);
        rb.position = snap.transform.position;
        rb.rotation = snap.transform.rotation;
    }

    public void ResetDelivery()
    {
        ReleaseSnap();

        // Let go of the hand first
        transform.SetParent(null, true);
        isHeld = false;
        isDelivered = false;

        // Restore normal physics
        rb.isKinematic = false;
        rb.useGravity = true;
        rb.interpolation = startInterpolation;

        // Zero velocity only works on a non-kinematic body, so do it after the lines above
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        Vector3 pos = resetPoint != null ? resetPoint.position : startPos;
        Quaternion rot = resetPoint != null ? resetPoint.rotation : startRot;

        transform.SetPositionAndRotation(pos, rot);
        rb.position = pos;
        rb.rotation = rot;
    }

    // Food never bumps into the player, so carrying it can't push you around
    void IgnorePlayer(Collider[] playerColliders)
    {
        if (ignoringPlayer || playerColliders == null) return;

        foreach (Collider mine in cols)
        {
            foreach (Collider theirs in playerColliders)
            {
                if (mine != null && theirs != null)
                    Physics.IgnoreCollision(mine, theirs, true);
            }
        }

        ignoringPlayer = true;
    }

    void ReleaseSnap()
    {
        if (currentSnap != null && currentSnap.Occupant == this)
            currentSnap.Occupant = null;

        currentSnap = null;
    }
}
