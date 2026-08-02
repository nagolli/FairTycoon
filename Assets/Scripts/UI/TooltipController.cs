using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class TooltipController : MonoBehaviour
{
    [SerializeField] private GameObject panel;

    [SerializeField] private TMP_Text cityName;
    [SerializeField] private TMP_Text cityPopulation;

    public static TooltipController Instance { get; private set; }

    private void Awake()
    {
        Instance = this;
    }

    public void Toogle(Town town)
    {
        if (panel.activeSelf)
        {
            Hide();
        }
        else
        {
            Show(town);
        }
    }

    public void Show(Town town)
    {
        panel.SetActive(true);

        cityName.text = town.name;
        cityPopulation.text = "Población: " + town.population.ToString("N0");
    }

    public void Hide()
    {
        panel.SetActive(false);
    }
}