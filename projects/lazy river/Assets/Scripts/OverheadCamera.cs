using UnityEngine;

// top down cam that follows the guy and turns so the river always goes up the screen
// in the rooms it backs out to show the whole thing, back in close for the river
// in the boss room it slowly spins all the way around to face back up the river, since that's where the next lap goes
public class OverheadCamera : MonoBehaviour
{
    public Transform target;
    public RiverGenerator river;
    public Vector3 offset = new Vector3(0f, 15f, -8f);
    public float roomZoom = 2.3f;     // how much further back it sits in a room
    public float turnSpeed = 2f;      // how fast it turns to match the river
    public float bossTurnSpeed = 10f; // degrees a second, the slow spin in the boss room

    private Vector3 velocity;
    private float yaw;                // which way the camera's facing, in degrees

    void LateUpdate()
    {
        bool inRoom = river.InRoom(target.position, out Vector3 middle);
        bool bossRoom = inRoom && middle == river.endSpot;

        if (bossRoom)
        {
            // facing back the way he came in, slow and steady
            Vector3 back = -river.directions[river.directions.Count - 1];
            yaw = Mathf.MoveTowardsAngle(yaw, Yaw(back), bossTurnSpeed * Time.deltaTime);
        }
        else
        {
            // turn smoothly toward the way the river's going so the bends don't jerk it around
            yaw = Mathf.LerpAngle(yaw, Yaw(river.HeadingAt(target.position)), turnSpeed * Time.deltaTime);
        }

        Vector3 turnedOffset = Quaternion.Euler(0f, yaw, 0f) * offset;
        Vector3 spot = target.position + turnedOffset;
        if (inRoom) spot = middle + turnedOffset * roomZoom;

        transform.position = Vector3.SmoothDamp(transform.position, spot, ref velocity, 0.35f);
        transform.rotation = Quaternion.LookRotation(-turnedOffset);
    }

    // direction to an angle around the up axis
    float Yaw(Vector3 direction)
    {
        return Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
    }
}
