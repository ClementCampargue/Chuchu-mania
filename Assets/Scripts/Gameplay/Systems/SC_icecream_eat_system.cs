
using Discord;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class SC_icecream_eat_system : MonoBehaviour
{
    public float selectionDelay = 0.08f;
    public SC_score_popup score_popup;

    [Header("Multiplier UI")]
    public TextMeshPro multiplierText;
    private int multiplier = 0;

    [Header("Eat Settings")]
    public bool progressiveEat = false;

    // Vitesse de remplissage de l'estomac
    public float eatSpeed = 5f;

    // Délai indépendant entre chaque glace mangée
    public float timeBetweenCreams = 0.1f;

    public bool isEating = false;

    private bool isSelecting = false;
    private bool forceEatAll = false;
    private bool cancelEatRequested = false;
    private bool isEatingCoroutineRunning = false;

    private Coroutine selectionCoroutine;
    private Coroutine eatingCoroutine;

    public List<SC_icecream_fall> selectedCreams =
        new List<SC_icecream_fall>();

    [Header("Ice Cream")]
    public List<Transform> creams_points =
        new List<Transform>();

    public List<SC_icecream_fall> creams =
        new List<SC_icecream_fall>();

    public int currrent_ice_cream;

    public InputActionReference eat_input;

    [Header("Fill System")]
    public Material mat;
    public Material mat2;

    private float displayedFill = 0f;
    private float targetFill = 0f;

    public float stomach_fill_per_cream = 0.2f;
    public float stomach_fill_speed = 5f;

    public float delayBetweenCreams = 0f;

    [Header("Spawn")]
    public float minDistanceForSpawn = 2f;

    [Header("Power Up")]
    public bool isPowerUpActive = false;

    [Header("Phase System")]
    private bool phase1Triggered = false;
    private bool phase2Triggered = false;
    private bool phase3Triggered = false;

    public static SC_icecream_eat_system instance;

    private SC_player player;

    private int eaten_cream;

    public SC_juiciness eat;
    public SC_juiciness maxcreams;
    public AudioSource eating_sfx;

    public AudioClip music;

    public bool caneat = true;
    public bool canfillup = true;

    // =========================================================
    // AWAKE
    // =========================================================

    private void Awake()
    {
        instance = this;
    }

    // =========================================================
    // START
    // =========================================================

    private void Start()
    {
        player = SC_player.instance;

        if (multiplierText != null)
            multiplierText.gameObject.SetActive(false);

        multiplier = 0;

        if (mat != null)
            mat.SetFloat("_Fill_amount", 0f);

        if (mat2 != null)
            mat2.SetFloat("_Fill_amount", 0f);
    }

    // =========================================================
    // UPDATE
    // =========================================================

    private void Update()
    {
        if (eat_input == null || eat_input.action == null)
            return;

        if (!eat_input.action.enabled)
            eat_input.action.Enable();

        if (player == null)
            return;

        // Remplissage indépendant de la consommation
        if (progressiveEat && displayedFill < targetFill)
        {
            displayedFill = Mathf.MoveTowards(
                displayedFill,
                targetFill,
                eatSpeed * Time.deltaTime
            );

            UpdateFillMaterials();

            CheckPhases();
            CheckPowerUp();

            if (isPowerUpActive)
                return;
        }

        if (!player.enabled || !caneat)
            return;

        if (isPowerUpActive)
            return;

        if (sc_health_system.instance == null)
            return;

        if (sc_health_system.instance.current_health <= 0)
        {
            if (isEating || isSelecting)
                OnPlayerDeath();

            return;
        }

        // START SELECTION

        if (eat_input.action.IsPressed() &&
            currrent_ice_cream > 0 &&
            player.isGrounded &&
            !isEating &&
            !isSelecting)
        {
            if (!player.canMove)
                return;

            selectionCoroutine = StartCoroutine(
                SelectionCoroutine()
            );
        }

        // RELEASE BUTTON

        if (!eat_input.action.IsPressed() &&
            isSelecting &&
            player.isGrounded &&
            !isEating)
        {
            isSelecting = false;
            forceEatAll = true;

            if (selectionCoroutine != null)
            {
                StopCoroutine(selectionCoroutine);
                selectionCoroutine = null;
            }

            eatingCoroutine = StartCoroutine(
                EatSelectedCreamsCoroutine()
            );
        }

        CheckPhases();
    }

    // =========================================================
    // SELECTION
    // =========================================================

    private IEnumerator SelectionCoroutine()
    {
        isSelecting = true;
        cancelEatRequested = false;

        multiplier = 0;
        selectedCreams.Clear();

        if (multiplierText != null)
        {
            multiplierText.gameObject.SetActive(true);
            UpdateMultiplierUI();
        }

        int i = creams.Count - 1;

        while (i >= 0 &&
               eat_input.action.IsPressed() &&
               !cancelEatRequested)
        {
            if (i >= creams.Count)
            {
                i--;
                continue;
            }

            SC_icecream_fall cream = creams[i];

            if (cream == null)
            {
                i--;
                continue;
            }

            MakeCreamImmediatelyAvailable(cream);

            cream.Select();

            selectedCreams.Add(cream);

            multiplier++;
            UpdateMultiplierUI();

            yield return new WaitForSeconds(selectionDelay);

            i--;
        }

        if (cancelEatRequested)
        {
            DeselectSelectedCreams();

            isSelecting = false;
            forceEatAll = false;
            cancelEatRequested = false;
        }

        selectionCoroutine = null;
    }

    // =========================================================
    // MAKE CREAM AVAILABLE
    // =========================================================

    private void MakeCreamImmediatelyAvailable(
        SC_icecream_fall cream)
    {
        if (cream == null ||
            cream.currentTargetPosition == null)
            return;

        if (!cream.hasLanded)
        {
            cream.transform.position = new Vector3(
                cream.transform.position.x,
                cream.currentTargetPosition.position.y,
                cream.transform.position.z
            );

            cream.hasLanded = true;
        }
    }

    // =========================================================
    // DESELECT
    // =========================================================

    private void DeselectSelectedCreams()
    {
        foreach (SC_icecream_fall cream in selectedCreams)
        {
            if (cream == null)
                continue;

            cream.Deselect();
        }

        selectedCreams.Clear();

        multiplier = 0;

        if (multiplierText != null)
            multiplierText.gameObject.SetActive(false);
    }

    // =========================================================
    // CANCEL EAT
    // =========================================================

    public void CancelEat()
    {
        if (!isEating && !isSelecting)
            return;

        cancelEatRequested = true;
        forceEatAll = false;
        isSelecting = false;

        if (!isEating)
        {
            if (selectionCoroutine != null)
            {
                StopCoroutine(selectionCoroutine);
                selectionCoroutine = null;
            }

            DeselectSelectedCreams();

            RealignRemainingCreams();

            cancelEatRequested = false;
        }
    }

    // =========================================================
    // REALIGN REMAINING CREAMS
    // =========================================================

    private void RealignRemainingCreams()
    {
        for (int i = 0; i < creams.Count; i++)
        {
            SC_icecream_fall cream = creams[i];

            if (cream == null)
                continue;

            cream.Deselect();

            if (i < creams_points.Count)
                cream.currentTargetPosition = creams_points[i];

            cream.hasLanded = false;
        }

        currrent_ice_cream = creams.Count;
    }

    // =========================================================
    // SPAWN
    // =========================================================

    public void get_cream(GameObject cream_type)
    {
        if (player == null || cream_type == null)
            return;

        if (Vector3.Distance(
            player.transform.position,
            transform.position) < minDistanceForSpawn)
            return;

        if (creams.Count >= creams_points.Count)
            return;

        SC_icecream_fall cream = Instantiate(
            cream_type,
            creams_points[creams_points.Count - 1].position,
            Quaternion.identity
        ).GetComponent<SC_icecream_fall>();

        if (cream == null)
            return;

        cream.currentTargetPosition = creams_points[creams.Count];
        cream.hasLanded = false;

        if (creams.Count == 9 && maxcreams != null)
            maxcreams.PlayJuice();

        creams.Add(cream);

        currrent_ice_cream = creams.Count;
    }

    // =========================================================
    // EAT ALL
    // =========================================================

    public void eat_all()
    {
        if (isEatingCoroutineRunning ||
            isEating ||
            creams.Count == 0)
            return;

        cancelEatRequested = false;

        selectedCreams.Clear();

        selectedCreams.AddRange(creams);

        multiplier = selectedCreams.Count;
        forceEatAll = true;

        eatingCoroutine = StartCoroutine(
            EatSelectedCreamsCoroutine()
        );
    }

    // =========================================================
    // EAT SELECTED CREAMS
    // =========================================================

    private IEnumerator EatSelectedCreamsCoroutine()
    {
        if (isEatingCoroutineRunning)
            yield break;

        isEatingCoroutineRunning = true;

        if (player == null)
        {
            isEatingCoroutineRunning = false;
            yield break;
        }

        if (selectedCreams.Count == 10)
            canfillup = true;

        // CANNOT FILL UP

        if (!canfillup)
        {
            isEating = true;

            DeselectSelectedCreams();

            yield return new WaitForSeconds(1f);

            isEating = false;
            isSelecting = false;
            forceEatAll = false;
            cancelEatRequested = false;
            isEatingCoroutineRunning = false;

            RealignRemainingCreams();

            eatingCoroutine = null;

            yield break;
        }

        // START EATING

        player.moveInput = Vector2.zero;

        SC_combo_system.Instance.ResetCombo();

        eaten_cream = 0;

        // Synchroniser le remplissage avec la valeur actuelle
        targetFill = displayedFill;

        if (multiplierText != null)
        {
            multiplierText.gameObject.SetActive(true);
            UpdateMultiplierUI();
        }

        isEating = true;

        if (eating_sfx != null)
            eating_sfx.Play();

        player.anim.SetBool("Eat", true);

        // EAT EACH CREAM

        for (int i = selectedCreams.Count - 1; i >= 0; i--)
        {
            if (cancelEatRequested)
                break;

            if (player == null)
                break;

            SC_icecream_fall cream = selectedCreams[i];

            if (cream == null)
                continue;

            if (!creams.Contains(cream))
                continue;

            StartCoroutine(ScaleBack());

            eaten_cream++;

            player.moveInput = Vector2.zero;

            cream.Deselect();

            SC_combo_system.Instance.AddToCombo(cream.type);

            // EAT CURRENT CREAM

            cream.Eat();

            creams.Remove(cream);

            currrent_ice_cream = creams.Count;

            // REALIGN

            RealignRemainingCreams();

            // STOMACH FILL
            // Ne bloque jamais la consommation.

            if (canfillup)
            {
                targetFill = Mathf.Clamp01(
                    targetFill + stomach_fill_per_cream
                );

                if (!progressiveEat)
                {
                    displayedFill = targetFill;
                    UpdateFillMaterials();
                }
            }

            CheckPhases();
            CheckPowerUp();

            if (isPowerUpActive)
                yield break;

            if (cancelEatRequested)
                break;

            // DELAY BETWEEN CREAMS
            // Seul ce paramètre contrôle le délai.
            // Le remplissage de l'estomac ne bloque pas ici.

            if (i > 0 && timeBetweenCreams > 0f)
            {
                yield return new WaitForSeconds(
                    timeBetweenCreams
                );
            }
            else
            {
                yield return null;
            }
        }

        // CLEANUP

        foreach (SC_icecream_fall cream in selectedCreams)
        {
            if (cream == null)
                continue;

            if (creams.Contains(cream))
            {
                cream.Deselect();
                cream.transform.localScale = Vector3.one;
            }
        }

        RealignRemainingCreams();

        // FINISH

        FinishEating();

        if (eaten_cream > 0 &&
            SceneManager.GetActiveScene().name != "TUTO")
        {
            SC_SaveManager.instance.AddAchievementProgress(
                AchievementType.eat100cream,
                eaten_cream
            );
        }

        selectedCreams.Clear();

        forceEatAll = false;
        isSelecting = false;
        cancelEatRequested = false;
        isEatingCoroutineRunning = false;

        eatingCoroutine = null;
    }

    // =========================================================
    // FINISH EATING
    // =========================================================

    private void FinishEating()
    {
        if (player != null)
        {
            player.anim.SetBool("Eat", false);
            player.moveInput = Vector2.zero;
        }

        if (multiplierText != null)
            multiplierText.gameObject.SetActive(false);

        if (eating_sfx != null)
            eating_sfx.Stop();

        calculate_score();

        isEating = false;
    }

    // =========================================================
    // FILL MATERIALS
    // =========================================================

    private void UpdateFillMaterials()
    {
        if (mat != null)
            mat.SetFloat("_Fill_amount", displayedFill);

        if (mat2 != null)
            mat2.SetFloat("_Fill_amount", displayedFill);
    }

    // =========================================================
    // PHASES
    // =========================================================

    private void CheckPhases()
    {
        if (!phase1Triggered && displayedFill >= 0.33f)
        {
            phase1Triggered = true;

            SC_phases.instance.NextPhase();
        }

        if (!phase2Triggered && displayedFill >= 0.66f)
        {
            phase2Triggered = true;

            SC_phases.instance.NextPhase();
        }

        if (!phase3Triggered && displayedFill >= 1f)
        {
            phase3Triggered = true;
        }
    }

    // =========================================================
    // POWER UP
    // =========================================================

    private void CheckPowerUp()
    {
        if (displayedFill >= 1f && !isPowerUpActive)
        {
            ActivatePowerUpInstant();
        }
    }

    public void ActivatePowerUpInstant()
    {
        if (isPowerUpActive)
            return;

        int creamsAlreadyEaten =
            (isEating || isEatingCoroutineRunning)
            ? eaten_cream
            : 0;

        isPowerUpActive = true;

        cancelEatRequested = true;

        isSelecting = false;
        forceEatAll = false;

        StopAllCoroutines();

        selectionCoroutine = null;
        eatingCoroutine = null;

        isEating = false;
        isEatingCoroutineRunning = false;
        cancelEatRequested = false;

        if (player != null)
        {
            player.anim.SetBool("Eat", false);
            player.moveInput = Vector2.zero;
        }

        if (eating_sfx != null)
            eating_sfx.Stop();

        displayedFill = 1f;
        targetFill = 1f;

        UpdateFillMaterials();

        CheckPhases();

        EatAllCreamsInstant(creamsAlreadyEaten);

        SC_music_manager.instance.update_music(music);

        player.powerup();
    }

    // =========================================================
    // EAT ALL INSTANT
    // =========================================================

    private void EatAllCreamsInstant(
        int creamsAlreadyEaten = 0)
    {
        eaten_cream = creamsAlreadyEaten + creams.Count;

        if (creams.Count == 0)
        {
            if (eaten_cream > 0)
                calculate_score();

            eaten_cream = 0;
            multiplier = 0;

            if (multiplierText != null)
                multiplierText.gameObject.SetActive(false);

            return;
        }

        SC_combo_system.Instance.ResetCombo();

        foreach (SC_icecream_fall cream in creams)
        {
            if (cream == null)
                continue;

            SC_combo_system.Instance.AddToCombo(cream.type);

            cream.Eat();
        }

        creams.Clear();
        selectedCreams.Clear();

        currrent_ice_cream = 0;

        if (canfillup)
        {
            displayedFill = 1f;
            targetFill = 1f;
            UpdateFillMaterials();
        }

        CheckPhases();

        calculate_score();

        if (eaten_cream > 0 &&
            SceneManager.GetActiveScene().name != "TUTO")
        {
            SC_SaveManager.instance.AddAchievementProgress(
                AchievementType.eat100cream,
                eaten_cream
            );
        }

        eaten_cream = 0;
        multiplier = 0;

        if (multiplierText != null)
            multiplierText.gameObject.SetActive(false);
    }

    // =========================================================
    // UI
    // =========================================================

    private void UpdateMultiplierUI()
    {
        if (multiplierText != null)
            multiplierText.text = "x" + multiplier;
    }

    private IEnumerator ScaleBack()
    {
        yield return new WaitForSeconds(0.1f);

        if (multiplierText != null)
            multiplierText.transform.localScale = Vector3.one;
    }

    // =========================================================
    // DAMAGE
    // =========================================================

    public void take_damage()
    {
        CancelEat();

        if (creams.Count == 0)
            return;

        int countToAffect = Mathf.Max(
            1,
            creams.Count / 2
        );

        List<SC_icecream_fall> creamsToAffect =
            creams.GetRange(
                creams.Count - countToAffect,
                countToAffect
            );

        foreach (SC_icecream_fall cream in creamsToAffect)
        {
            if (cream == null)
                continue;

            cream.BounceAndBlink();

            creams.Remove(cream);
        }
    }

    // =========================================================
    // PLAYER DEATH
    // =========================================================

    public void OnPlayerDeath()
    {
        StopAllCoroutines();

        selectionCoroutine = null;
        eatingCoroutine = null;

        cancelEatRequested = false;
        isEatingCoroutineRunning = false;
        isSelecting = false;
        forceEatAll = false;
        isEating = false;

        if (player != null)
        {
            player.anim.SetBool("Eat", false);
            player.moveInput = Vector2.zero;
        }

        if (eating_sfx != null)
            eating_sfx.Stop();

        if (multiplierText != null)
            multiplierText.gameObject.SetActive(false);

        foreach (SC_icecream_fall cream in creams)
        {
            if (cream == null)
                continue;

            cream.Deselect();
            cream.BounceAndBlink();
        }

        creams.Clear();
        selectedCreams.Clear();

        currrent_ice_cream = 0;
        multiplier = 0;
        eaten_cream = 0;

        Debug.Log(
            "PLAYER DEATH : toutes les glaces sont éjectées."
        );
    }

    // =========================================================
    // COMPATIBILITY
    // =========================================================

    public void destroy_all_cream()
    {
        OnPlayerDeath();
    }

    // =========================================================
    // SCORE
    // =========================================================

    private void calculate_score()
    {
        int score = (int)(
            10 *
            eaten_cream *
            eaten_cream
        );

        SC_score.Instance.AddScore(score);

        if (eaten_cream == 10)
        {
            sc_health_system.instance.heal();
        }

        Debug.Log(
            "Crèmes mangées : " +
            eaten_cream +
            " | Score : " +
            score
        );

        if (score_popup != null && player != null)
        {
            SC_score_popup score_popup_ = Instantiate(
                score_popup,
                player.transform.position + Vector3.up / 2,
                Quaternion.identity
            );

            if (eaten_cream == 10)
                score_popup_.display_text(
                    true,
                    score,
                    eaten_cream
                );
            else
                score_popup_.display_text(
                    false,
                    score,
                    eaten_cream
                );
        }
    }

    // =========================================================
    // DEBUG
    // =========================================================

    [ContextMenu("DEBUG - Fill Stomach")]
    public void DebugFillStomach()
    {
        displayedFill += 0.25f;

        displayedFill = Mathf.Clamp01(displayedFill);
        targetFill = displayedFill;

        UpdateFillMaterials();

        CheckPhases();

        Debug.Log(
            "DEBUG: Stomach filled to " +
            displayedFill
        );
    }

    public void DebugEat5Creams()
    {
        int creamCount = 5;

        if (!canfillup)
        {
            Debug.Log("DEBUG: Cannot fill stomach.");
            return;
        }

        targetFill = Mathf.Clamp01(
            targetFill +
            stomach_fill_per_cream * creamCount
        );

        if (!progressiveEat)
        {
            displayedFill = targetFill;
            UpdateFillMaterials();
        }

        CheckPhases();
        CheckPowerUp();

        Debug.Log(
            "DEBUG: 5 creams eaten. Stomach fill: " +
            displayedFill
        );
    }

    // =========================================================
    // RESET
    // =========================================================

    public void ResetSystem()
    {
        StopAllCoroutines();

        selectionCoroutine = null;
        eatingCoroutine = null;

        foreach (SC_icecream_fall cream in creams)
        {
            if (cream != null)
                Destroy(cream.gameObject);
        }

        creams.Clear();
        selectedCreams.Clear();

        currrent_ice_cream = 0;

        multiplier = 0;
        eaten_cream = 0;

        isEating = false;
        isSelecting = false;
        forceEatAll = false;

        cancelEatRequested = false;
        isEatingCoroutineRunning = false;

        isPowerUpActive = false;

        phase1Triggered = false;
        phase2Triggered = false;
        phase3Triggered = false;

        displayedFill = 0f;
        targetFill = 0f;

        UpdateFillMaterials();

        if (multiplierText != null)
        {
            multiplierText.text = "x0";
            multiplierText.gameObject.SetActive(false);
            multiplierText.transform.localScale = Vector3.one;
        }

        if (eating_sfx != null)
            eating_sfx.Stop();

        if (player != null)
        {
            player.anim.SetBool("Eat", false);
            player.moveInput = Vector2.zero;
        }
    }

    // =========================================================
    // SPAWN MAX ICE CREAMS
    // =========================================================

    public void SpawnMaxIceCreams(GameObject cream_type)
    {
        if (cream_type == null)
            return;

        while (creams.Count < creams_points.Count)
        {
            SC_icecream_fall cream = Instantiate(
                cream_type,
                creams_points[creams_points.Count - 1].position,
                Quaternion.identity
            ).GetComponent<SC_icecream_fall>();

            if (cream == null)
                break;

            cream.currentTargetPosition =
                creams_points[creams.Count];

            cream.hasLanded = false;

            creams.Add(cream);

            currrent_ice_cream = creams.Count;
        }
    }
}
