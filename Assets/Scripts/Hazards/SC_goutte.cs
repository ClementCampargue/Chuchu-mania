
using UnityEngine;

public class SC_goutte : MonoBehaviour
{
    [Header("Paramètres")]
    public float vitesseChute = 5f;
    public float rayonDetection = 0.1f;
    public float distanceRaycast = 0.2f;
    public GameObject objetASpawn;
    private GameObject gb;
    public SpriteMask mask;
    private bool collisionDetectee = false;

    void Update()
    {
        if (collisionDetectee) return;

        float distance = vitesseChute * Time.deltaTime;

        RaycastHit2D hit = Physics2D.CircleCast(
            transform.position,
            rayonDetection,
            Vector2.down,
            distance + distanceRaycast
        );

        if (hit.collider != null && hit.collider.CompareTag("Ground_goutte"))
        {
            collisionDetectee = true;

            // Récupérer le script sur l'objet touché ou l'un de ses parents
            MaskCollider2D scriptParent = hit.collider.transform.parent
                .GetComponentInChildren<MaskCollider2D>();

            if (objetASpawn != null)
            {
                gb = Instantiate(objetASpawn, hit.point, Quaternion.identity);
            }

            if (scriptParent != null)
            {
                // Tu peux maintenant accéder aux variables et fonctions du script
                scriptParent.AddMask(gb.GetComponentInChildren<SpriteMask>());
            }
            Destroy(gameObject);
            return;
        }

        transform.position += Vector3.down * distance;
    }
}
