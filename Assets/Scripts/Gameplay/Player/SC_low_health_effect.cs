

using System.Collections;
using UnityEngine;

public class SC_low_health_effect : MonoBehaviour
{
    private Material mat;
    private Coroutine lowHealthCoroutine;
    private sc_health_system health;

    [Header("Low Health Warning")]
    public Color red;
    public Color white = Color.white;
    public float lowHealthBlinkRate = 0.2f;

    private void Awake()
    {
        mat = GetComponent<SpriteRenderer>().material;
    }

    private void Start()
    {
        health = sc_health_system.instance;
        CheckLowHealth();
    }

    private void OnEnable()
    {
        if (mat != null)
            CheckLowHealth();
    }

    private void OnDisable()
    {
        if (lowHealthCoroutine != null)
        {
            StopCoroutine(lowHealthCoroutine);
            lowHealthCoroutine = null;
        }
    }

    private void Update()
    {
        CheckLowHealth();
    }

    private void CheckLowHealth()
    {
        if (health == null)
            health = sc_health_system.instance;

        if (health == null || mat == null)
            return;

        if (health.current_health == 1)
        {
            if (lowHealthCoroutine == null)
                lowHealthCoroutine = StartCoroutine(LowHealthBlink());
        }
        else
        {
            if (lowHealthCoroutine != null)
            {
                StopCoroutine(lowHealthCoroutine);
                lowHealthCoroutine = null;
            }

            mat.SetColor("_Color", white);
        }
    }

    private IEnumerator LowHealthBlink()
    {
        bool toggle = false;

        while (health != null && health.current_health == 1)
        {
            if (toggle)
                mat.SetColor("_Color", white);
            else
                mat.SetColor("_Color", red);

            toggle = !toggle;

            yield return new WaitForSeconds(lowHealthBlinkRate);
        }

        mat.SetColor("_Color", white);
        lowHealthCoroutine = null;
    }
}
