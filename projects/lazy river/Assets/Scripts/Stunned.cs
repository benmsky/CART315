using UnityEngine;

// the beaten evil lifeguard, left standing in the room seeing stars
// the boss makes one of these when you beat him, then goes off to wait at the end of the next river
public class Stunned : MonoBehaviour
{
    private Transform picture;
    private Transform stars;

    public void Build(Texture2D sprite, float size)
    {
        picture = FlatPicture.Make(sprite, transform, 0.3f, size);
        Renderer look = picture.GetComponent<Renderer>();
        look.material.color = new Color(0.8f, 0.8f, 0.85f); // a bit washed out
        look.receiveShadows = false; // the stars' shadows were sliding all over him and looked like glitching
        picture.gameObject.AddComponent<FaceCamera>();

        // little yellow stars going around his head. made in the picture's space so they stay over his head on screen
        stars = new GameObject("Stars").transform;
        stars.SetParent(picture, false);
        stars.localPosition = new Vector3(0f, 0.4f, -0.3f); // top of the picture, a bit up off the water
        Material yellow = new Material(Shader.Find("Standard"));
        yellow.color = new Color(1f, 0.9f, 0.2f);
        for (int i = 0; i < 3; i++)
        {
            GameObject star = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            DestroyImmediate(star.GetComponent<Collider>());
            Renderer starLook = star.GetComponent<Renderer>();
            starLook.material = yellow;
            starLook.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            star.transform.SetParent(stars, false);
            star.transform.localPosition = Quaternion.Euler(0f, 0f, i * 120f) * Vector3.up * 0.13f;
            star.transform.localScale = Vector3.one * 0.07f;
        }
    }

    void Update()
    {
        stars.Rotate(0f, 0f, 200f * Time.deltaTime);

        // sways a little like he's about to tip over
        picture.localPosition = new Vector3(Mathf.Sin(Time.time * 1.2f) * 0.1f, 0.3f, 0f);
    }
}
