using UnityEngine;
using System.Collections.Generic;

[RequireComponent(typeof(SpriteRenderer))]
[RequireComponent(typeof(PolygonCollider2D))]
public class MaskCollider2D : MonoBehaviour
{
    public List<SpriteMask> masks = new List<SpriteMask>();

    private SpriteRenderer spriteRenderer;
    private PolygonCollider2D polygonCollider;

    void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        polygonCollider = GetComponent<PolygonCollider2D>();
    }

    public void AddMask(SpriteMask mask)
    {
        if (mask == null || masks.Contains(mask))
            return;

        masks.Add(mask);
    }

    void LateUpdate()
    {
        // Supprime les masques détruits
        masks.RemoveAll(mask => mask == null);

        if (spriteRenderer.sprite == null || masks.Count == 0)
        {
            polygonCollider.enabled = false;
            return;
        }

        UpdateCollider();
    }

    void UpdateCollider()
    {
        Bounds spriteBounds = spriteRenderer.bounds;

        float minX = spriteBounds.min.x;
        float maxX = spriteBounds.max.x;
        float minY = spriteBounds.min.y;
        float maxY = spriteBounds.max.y;

        bool hasValidMask = false;

        foreach (SpriteMask mask in masks)
        {
            if (mask == null)
                continue;

            Bounds maskBounds = mask.bounds;

            float newMinX = Mathf.Max(minX, maskBounds.min.x);
            float newMaxX = Mathf.Min(maxX, maskBounds.max.x);
            float newMinY = Mathf.Max(minY, maskBounds.min.y);
            float newMaxY = Mathf.Min(maxY, maskBounds.max.y);

            if (newMinX >= newMaxX || newMinY >= newMaxY)
                continue;

            minX = newMinX;
            maxX = newMaxX;
            minY = newMinY;
            maxY = newMaxY;

            hasValidMask = true;
        }

        if (!hasValidMask)
        {
            polygonCollider.enabled = false;
            return;
        }

        polygonCollider.enabled = true;

        Vector2 a = transform.InverseTransformPoint(
            new Vector3(minX, minY, transform.position.z));

        Vector2 b = transform.InverseTransformPoint(
            new Vector3(maxX, minY, transform.position.z));

        Vector2 c = transform.InverseTransformPoint(
            new Vector3(maxX, maxY, transform.position.z));

        Vector2 d = transform.InverseTransformPoint(
            new Vector3(minX, maxY, transform.position.z));

        polygonCollider.pathCount = 1;
        polygonCollider.SetPath(0, new Vector2[] { a, b, c, d });
    }
}