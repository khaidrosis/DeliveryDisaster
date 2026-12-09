using UnityEngine;

// Put this on the same object as the hazard's collider.
// Touching it (you, or the food you carry) costs an attempt and sends carried food back to its reset point.
public class PlaneHazard : MonoBehaviour
{
    public GameManager gameManager;

    // You and the food you carry can touch the hazard in the same moment. Only one penalty per touch.
    private static float nextPenaltyTime = 0f;

    void Start()
    {
        Collider col = GetComponent<Collider>();

        if (col == null)
            Debug.LogError("PlaneHazard: no Collider on THIS object. The script must be on the same object as the collider.");
        else if (!col.isTrigger)
            Debug.LogWarning("PlaneHazard: collider is not set to Is Trigger.");

        if (gameManager == null)
            Debug.LogError("PlaneHazard: Game Manager slot is empty.");
    }

    void OnTriggerEnter(Collider other)
    {
        Touch(other);
    }

    // Backup in case the collider is not a trigger
    void OnCollisionEnter(Collision collision)
    {
        Touch(collision.collider);
    }

    void Touch(Collider other)
    {
        if (gameManager != null && !gameManager.isPlaying) return;

        // The food hit the hazard (carried food is a child of the player, so check this first)
        DeliveryObject food = other.GetComponentInParent<DeliveryObject>();
        if (food != null)
        {
            if (food.IsDelivered) return;   // already safely on a table

            Debug.Log("Delivery hit a hazard!");
            food.ResetDelivery();
            Penalize();
            return;
        }

        // The player hit the hazard
        if (other.GetComponentInParent<PlayerController>() == null) return;

        Debug.Log("Stepped on a hazard!");

        // Whatever you're carrying goes back too
        foreach (DeliveryObject d in DeliveryObject.All)
        {
            if (d.IsHeld)
                d.ResetDelivery();
        }

        Penalize();
    }

    void Penalize()
    {
        if (Time.time < nextPenaltyTime) return;
        nextPenaltyTime = Time.time + 0.5f;

        if (gameManager != null)
            gameManager.LoseAttempt();
    }
}