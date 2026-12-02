using UnityEngine;

// top down cam that never turns so twin stick doesn't get confusing
// no player yet so it just floats down the river on its own
public class OverheadCamera : MonoBehaviour
{
    public Transform target;
    public RiverGenerator river;
    public Vector3 offset = new Vector3(0f, 20f, -11f);
    public float floatSpeed = 4f;

    private float floatDistance;
    private Vector3 velocity;

    void Start()
    {
        transform.rotation = Quaternion.LookRotation(-offset);
        river.onGenerated += BackToStart;
    }

    void LateUpdate()
    {
        Vector3 lookAt;
        if (target != null)
        {
            lookAt = target.position;
        }
        else
        {
            floatDistance = (floatDistance + floatSpeed * Time.deltaTime) % river.totalLength;
            lookAt = river.PointAlong(floatDistance);
        }

        transform.position = Vector3.SmoothDamp(transform.position, lookAt + offset, ref velocity, 0.35f);
    }

    // new river, snap back to the top
    void BackToStart()
    {
        floatDistance = 0f;
        transform.position = river.points[0] + offset;
    }
}
