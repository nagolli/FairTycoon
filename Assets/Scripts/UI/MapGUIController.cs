using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class MapGUIController : MonoBehaviour
{

    [SerializeField] TMP_Text moneyText;
    [SerializeField] TMP_Text dateText;
    [SerializeField] TMP_Text daysText;
    [SerializeField] TMP_Text locationText;
    [SerializeField] Canvas container;

    [SerializeField] Button AttractionsButton;
    [SerializeField] Button NextDayButton;
    private GameLogic gameLogic;

    private CityView hoveredCity;

    [Header("Modal Prefabs")]
    private AttractionsListController attractionsList;
    private AttractionsBuyController attractionsBuy;


    private void Start()
    {
        gameLogic = GameManager.gameLogic;
        Refresh();
        attractionsBuy = AttractionsBuyController.Create(Resources.Load<AttractionsBuyController>("UI/BuyAttractions"), this, container.transform, onBuyAttraction: () =>
        {
            Refresh();
        }, false);
        attractionsList = AttractionsListController.Create(Resources.Load<AttractionsListController>("UI/AttractionsList"), this, container.transform, ref gameLogic, attractionsBuy, false);
        AttractionsButton.onClick.AddListener(() =>
        {
            HideBuyAttractions();
            attractionsList.Toggle(ref gameLogic);
        });
        NextDayButton.onClick.AddListener(() =>
        {
            gameLogic.nextDay();
            attractionsList.Hide();
            attractionsBuy.Hide();
            Refresh();
        });
    }

    private void Refresh()
    {
        if (GameManager.gameLogic == null)
        {
            GameManager.gameLogic = new GameLogic();
            GameManager.gameLogic.SetTestingValues();
        }
        if (gameLogic == null)
        {
            gameLogic = GameManager.gameLogic;
        }
        if (gameLogic != null)
        {
            moneyText.text = gameLogic.money.ToString("N2") + " €";
            dateText.text = gameLogic.date.ToString("dd MMM yyyy");
            daysText.text = $"Día {gameLogic.daysInPlace}";
            locationText.text = gameLogic.currentPlace?.name ?? "En tránsito";
        }
    }

    private void Update()
    {
        Vector2 mouse = Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue());
        Collider2D hit = Physics2D.OverlapPoint(mouse);
        CityView city = hit != null ? hit.GetComponentInParent<CityView>() : null;

        if (city == hoveredCity)
            return;

        if (hoveredCity != null)
            TooltipController.Instance.Hide();

        hoveredCity = city;

        if (hoveredCity != null)
        {
            // Recupera el Town real desde el MapController
            Debug.Log("Town real instance: " + hoveredCity.town.GetHashCode());
            TooltipController.Instance.Show(hoveredCity.town);
        }
    }


    internal void OpenListAttractions()
    {
        attractionsList.Show(ref gameLogic);
    }

    internal void HideListAttractions()
    {
        attractionsList.Hide();
    }

    internal void OpenBuyAttractions()
    {
        attractionsBuy.Show(ref gameLogic);
    }

    internal void HideBuyAttractions()
    {
        attractionsBuy.Hide();
    }
}