using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SC_screenshot_transition : MonoBehaviour
{
    public Camera targetCamera;
    public RenderTexture outputTexture;

    private RenderTexture tempRT;
    public static SC_screenshot_transition instance;
    public Animator anim;
    private void Awake()
    {
        instance = this;
    }

    private void Start()
    {
        RenderTexture previous = RenderTexture.active;

        RenderTexture.active = outputTexture;
        GL.Clear(true, true, Color.clear);

        RenderTexture.active = previous;
    }
    public void Capture(string scene)
    {
        // Sauvegarde état initial
        RenderTexture previousRT = targetCamera.targetTexture;
        SC_game_master.instance.previousScene = SceneManager.GetActiveScene().name;
        // Assure la RT active
        RenderTexture.active = outputTexture;

        // Force le rendu dans la RenderTexture (ponctuel)
        targetCamera.targetTexture = outputTexture;
        targetCamera.Render();

        // Nettoyage état
        targetCamera.targetTexture = previousRT;
        RenderTexture.active = null;
        if (anim.enabled)
        {
            anim.SetTrigger("Trigger");
        }
        else
        {
            anim.enabled = true;
        }
        SC_player.instance.transform.parent = SC_game_master.instance.transform;
        SceneManager.LoadScene(scene);
    }

    public void restore_timescale()
    {
        Time.timeScale = 1;
    }
}