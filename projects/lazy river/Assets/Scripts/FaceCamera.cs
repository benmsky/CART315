using UnityEngine;

// keeps something lying flat the right way up on screen when the camera turns around
// the boss and the 3 FT writing use it
public class FaceCamera : MonoBehaviour
{
    void LateUpdate()
    {
        Vector3 screenUp = Camera.main.transform.forward;
        screenUp.y = 0f;
        if (screenUp == Vector3.zero) return;
        transform.rotation = Quaternion.LookRotation(Vector3.down, screenUp); // lying flat, top pointing up the screen
    }
}
