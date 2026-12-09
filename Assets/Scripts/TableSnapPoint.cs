using System.Collections.Generic;
using UnityEngine;

// Put this on an empty GameObject (child of the table) where a delivery should sit.
// The empty's position and rotation are exactly where the DeliveryObject ends up.
public class TableSnapPoint : MonoBehaviour
{
    public static readonly List<TableSnapPoint> All = new List<TableSnapPoint>();

    public DeliveryObject Occupant { get; set; }
    public bool IsFree => Occupant == null;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ClearStatics()
    {
        All.Clear();
    }

    void OnEnable()
    {
        All.Add(this);
    }

    void OnDisable()
    {
        All.Remove(this);
    }

    public static TableSnapPoint FindNearestFree(Vector3 from, float maxDistance)
    {
        TableSnapPoint best = null;
        float bestDist = maxDistance;

        foreach (TableSnapPoint p in All)
        {
            if (!p.IsFree) continue;

            float d = Vector3.Distance(from, p.transform.position);
            if (d <= bestDist)
            {
                bestDist = d;
                best = p;
            }
        }

        return best;
    }

    void OnDrawGizmos()
    {
        Gizmos.color = IsFree ? Color.green : Color.red;
        Gizmos.DrawWireSphere(transform.position, 0.15f);
        Gizmos.DrawLine(transform.position, transform.position + transform.forward * 0.3f);
    }
}
