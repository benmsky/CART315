using UnityEngine;

// top down cam that follows the guy and turns so the river always goes up the screen
// in the rooms it backs out to show the whole thing, back in close for the river
public class OverheadCamera : MonoBehaviour
{
    public Transform target;
    public RiverGenerator river;
    public Vector3 offset = new Vector3(0f, 15f, -8f);
    public float roomZoom = 2.3f;   // how much further back it sits in a room
    public float turnSpeed = 2f;    // how fast it turns to match the river

    private Vector3 velocity;
    private Vector3 heading = Vector3.forward;

    void LateUpdate()
    {
        // turn slowly toward the way the river's going so the bends don't jerk it around
        heading = Vector3.Slerp(heading, river.HeadingAt(target.position), turnSpeed * Time.deltaTime);
        Vector3 turnedOffset = Quaternion.LookRotation(heading) * offset;

        Vector3 spot = target.position + turnedOffset;
        if (river.InRoom(target.position, out Vector3 middle)) spot = middle + turnedOffset * roomZoom;

        transform.position = Vector3.SmoothDamp(transform.position, spot, ref velocity, 0.35f);
        transform.rotation = Quaternion.LookRotation(-turnedOffset);
    }
}
