using UnityEngine;


public class SC_debug : MonoBehaviour
{
    private SC_icecream_eat_system eat;
    public GameObject fps;
    public GameObject cream;
    void Start()
    {
        eat = SC_icecream_eat_system.instance;
    }

    void Update()
    {
        if(PlayerPrefs.GetFloat("Cheats") == 0)
        {
            fps.SetActive(true);
            if (Input.GetKeyDown(KeyCode.X))
            {
                SC_SaveManager.instance.ClearAllSaves();
            }
            if (Input.GetKeyDown(KeyCode.T))
            {
                SC_score.Instance.score = 1000;
                eat.ActivatePowerUpInstant();
            }
            if (Input.GetKeyDown(KeyCode.M))
            {
                SC_SaveManager.instance.Addmoney(100);
            }
            if (Input.GetKeyDown(KeyCode.O))
            {
                SC_icecream_eat_system.instance.DebugEat5Creams();
            }

            if (Input.GetKeyDown(KeyCode.R))
            {
                SC_player.instance.Revive();
            }

            if (Input.GetKeyDown(KeyCode.N))
            {
                SC_phases.instance.NextPhase();
            }

            if (Input.GetKeyDown(KeyCode.B))
            {
                Time.timeScale = 5;
            }

            if (Input.GetKeyDown(KeyCode.K))
            {
                SC_player.instance.Die();
            }
            if (Input.GetKeyDown(KeyCode.F))
            {
                SC_icecream_eat_system.instance.get_cream(cream);
            }
        }
        else
        {
            fps.SetActive(false);

        }

    }
}

