using UnityEngine;

// a png lying flat on the water, facing up. top of the image = the way the parent faces
// everybody in the game is one of these
public static class FlatPicture
{
    public static Transform Make(Texture2D picture, Transform parent, float height, float size)
    {
        // cutout so the empty parts of the png don't show, still gets a shadow
        Material material = new Material(Shader.Find("Standard"));
        material.mainTexture = picture;
        material.SetFloat("_Glossiness", 0f);
        material.SetFloat("_Mode", 1f);
        material.SetFloat("_Cutoff", 0.5f);
        material.SetOverrideTag("RenderType", "TransparentCutout");
        material.EnableKeyword("_ALPHATEST_ON");
        material.renderQueue = 2450;

        GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Object.DestroyImmediate(quad.GetComponent<Collider>()); // right away, only the parent's collider should count
        quad.GetComponent<Renderer>().material = material;
        quad.transform.SetParent(parent, false);
        quad.transform.localPosition = Vector3.up * height;
        quad.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); // lie it flat facing up
        quad.transform.localScale = Vector3.one * size;
        return quad.transform;
    }
}
