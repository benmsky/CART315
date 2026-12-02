using UnityEngine;

// top down cam that follows the guy and never turns, so WASD always means the same thing
public class OverheadCamera : MonoBehaviour
{
    public Transform target;
    public Vector3 offset = new Vector3(0f, 15f, -8f);

    private Vector3 velocity;

    void Start()
    {
        transform.rotation = Quaternion.LookRotation(-offset);
    }

    void LateUpdate()
    {
        transform.position = Vector3.SmoothDamp(transform.position, target.position + offset, ref velocity, 0.35f);
    }
}
