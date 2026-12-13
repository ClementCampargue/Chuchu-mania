
using UnityEngine;

[RequireComponent(typeof(SpriteMask))]
public class RevealCircleMask : MonoBehaviour
{
    private SpriteMask mask;

    public float Radius
    {
        get
        {
            if (mask == null) return 0f;

            Vector3 scale = transform.lossyScale;
            Bounds bounds = mask.sprite.bounds;

            return Mathf.Max(
                bounds.extents.x * scale.x,
                bounds.extents.y * scale.y
            );
        }
    }

    private void Awake()
    {
        mask = GetComponent<SpriteMask>();
    }

    public Vector2 Center => transform.position;
}
