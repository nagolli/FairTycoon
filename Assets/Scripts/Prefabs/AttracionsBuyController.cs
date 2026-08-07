using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class AttractionsBuyController : MonoBehaviour
{
    #region visibility
    public static AttractionsBuyController Instance { get; private set; }
    [SerializeField] private GameObject panel;
    [SerializeField] private Button buttonHide;
    private GameLogic gameLogic;
    private MapGUIController parentController;
    private System.Action onBuyAttraction;

    public static AttractionsBuyController Create(AttractionsBuyController prefab, MapGUIController parentController, Transform parent, Action onBuyAttraction, bool visible = true)
    {
        if (Instance != null)
            return Instance;

        AttractionsBuyController controller = Instantiate(prefab, parent, false);
        if (!visible)
            controller.gameObject.SetActive(false);
        controller.parentController = parentController;
        controller.onBuyAttraction = onBuyAttraction;

        return controller.GetComponent<AttractionsBuyController>();
    }

    private void Awake()
    {
        Instance = this;
        Initialize();
    }

    public void Toggle(ref GameLogic game)
    {
        if (panel.activeSelf)
        {
            Hide();
        }
        else
        {
            gameLogic = game;
            Show(ref game);
        }
    }

    #endregion
    [SerializeField] private TMP_Text categoryDescription;
    [SerializeField] private TMP_Text rideDescription;

    [SerializeField] private Button trailer1Button;
    [SerializeField] private Button trailer2Button;
    [SerializeField] private Button trailer3Button;
    [SerializeField] private Button trailer4Button;

    [SerializeField] private Button buttonKids;

    [SerializeField] private Button buttonModerate;

    [SerializeField] private Button buttonThrilling;

    [SerializeField] private Button buttonRollerCoaster;

    [SerializeField] private Button buttonStall;

    [SerializeField] private Button buttonService;

    [SerializeField] private Button buttonSpectacle;


    private Dictionary<string, List<AttractionData>> rides = new();
    private string selectedCategory;
    private Dictionary<string, AttractionData> selectedRide = new();
    [SerializeField] private Transform rideSelector;


    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        Initialize();
    }

    // Update is called once per frame
    void Update()
    {

    }

    public void Open(List<AttractionData> availableRides)
    {
        foreach (AttractionData ride in availableRides)
        {
            rides[ride.category].Add(ride);
        }
        if (selectedCategory == null)
        {
            SelectCategory("kids");
        }
        if (selectedCategory != null && selectedRide[selectedCategory] == null && rides[selectedCategory].Count > 0)
        {
            SelectRide(rides[selectedCategory][0]);
        }
    }

    private void FillRideList()
    {
        foreach (Transform child in rideSelector)
            Destroy(child.gameObject);
        Button rideButtonPrefab = Resources.Load<Button>("UI/BuyAttractionButton");
        foreach (AttractionData ride in rides[selectedCategory])
        {
            Button button = Instantiate(rideButtonPrefab, rideSelector);

            button.onClick.AddListener(() => SelectRide(ride));
        }
    }

    private void SelectCategory(string category)
    {
        selectedCategory = category;
        UpdateCategoryDescription();
        if (selectedRide[selectedCategory] == null && rides[selectedCategory].Count > 0)
        {
            SelectRide(rides[selectedCategory][0]);
        }
        SelectRide(null);
        FillRideList();
    }

    private void SelectRide(AttractionData ride)
    {
        if (ride != null)
            selectedRide[selectedCategory] = ride;
        UpdateRideDescription();
    }

    private void UpdateRideDescription()
    {
        AttractionData ride = selectedRide[selectedCategory];
        if (rideDescription == null)
        {
            return;
        }
        if (ride == null)
        {
            rideDescription.SetText("");
            trailer1Button.gameObject.SetActive(false);
            trailer2Button.gameObject.SetActive(false);
            trailer3Button.gameObject.SetActive(false);
            trailer4Button.gameObject.SetActive(false);
        }
        else
        {
            rideDescription.SetText(
                ride.labels[CountryId.ES.ToString()] + ":\n" +
                ride.cost.buy + "€\n" +
                String.Join(",", ride.tags) + "\n" +
                ride.description[CountryId.ES.ToString()]);

            if (gameLogic.money < ride.cost.buy)
            {
                trailer1Button.interactable = false;
                trailer2Button.interactable = false;
                trailer3Button.interactable = false;
                trailer4Button.interactable = false;
            }
            else
            {
                trailer1Button.interactable = true;
                trailer2Button.interactable = true;
                trailer3Button.interactable = true;
                trailer4Button.interactable = true;
            }

            if (ride.trailers.Count > 0)
            {
                //Enabled no funciona
                trailer1Button.gameObject.SetActive(true);
                trailer1Button.transform.GetChild(0).GetComponent<TMPro.TMP_Text>().text = ride.trailers[0].count == 1 ? "1 trailer" : ride.trailers[0].count + " trailers";
            }
            else
            {
                trailer1Button.gameObject.SetActive(false);
            }
            if (ride.trailers.Count > 1)
            {
                trailer2Button.gameObject.SetActive(true);
                trailer2Button.transform.GetChild(0).GetComponent<TMPro.TMP_Text>().text = ride.trailers[1].count + " trailers";
            }
            else
            {
                trailer2Button.gameObject.SetActive(false);
            }
            if (ride.trailers.Count > 2)
            {
                trailer3Button.gameObject.SetActive(true);
                trailer3Button.transform.GetChild(0).GetComponent<TMPro.TMP_Text>().text = ride.trailers[2].count + " trailers";
            }
            else
            {
                trailer3Button.gameObject.SetActive(false);
            }
            if (ride.trailers.Count > 3)
            {
                trailer4Button.gameObject.SetActive(true);
                trailer4Button.transform.GetChild(0).GetComponent<TMPro.TMP_Text>().text = ride.trailers[3].count + " trailers";
            }
            else
            {
                trailer4Button.gameObject.SetActive(false);
            }
        }
    }

    private void UpdateCategoryDescription()
    {
        categoryDescription.SetText(DataManager.getAttractionType(selectedCategory).label[CountryId.ES.ToString()]);
    }

    private void BuyRide(int trailers)
    {
        gameLogic.BuyRide(selectedRide[selectedCategory], trailers);
        Hide();
        parentController.OpenListAttractions();
        onBuyAttraction?.Invoke();
    }

    public void Show(ref GameLogic game)
    {
        if (!initialized)
        {
            Initialize();
        }
        panel.SetActive(true);
        //Set available rides
        List<AttractionData> availableRides = new List<AttractionData>();
        DataManager.getAttractions().Values.ToList().ForEach(ride =>
        {
            availableRides.Add(ride);
        });
        Open(availableRides);
    }

    public void Hide()
    {
        panel.SetActive(false);
        foreach (var list in rides.Values)
        {
            list.Clear();
        }
    }

    private bool initialized = false;

    public void Initialize()
    {
        if (initialized)
        {
            return;
        }
        initialized = true;
        foreach (string category in DataManager.getAttractionTypes().Keys)
        {
            rides.Add(category, new List<AttractionData>());
            selectedRide.Add(category, null);
        }
        buttonKids.onClick.AddListener(() => SelectCategory("kids"));
        buttonModerate.onClick.AddListener(() => SelectCategory("moderate"));
        buttonThrilling.onClick.AddListener(() => SelectCategory("thrilling"));
        buttonRollerCoaster.onClick.AddListener(() => SelectCategory("rollerCoaster"));
        buttonStall.onClick.AddListener(() => SelectCategory("stall"));
        buttonService.onClick.AddListener(() => SelectCategory("services"));
        buttonSpectacle.onClick.AddListener(() => SelectCategory("spectacles"));

        buttonHide.onClick.AddListener(() =>
        {
            parentController.OpenListAttractions();
            Hide();
        }
        );

        trailer1Button.onClick.AddListener(() => BuyRide(0));
        trailer2Button.onClick.AddListener(() => BuyRide(1));
        trailer3Button.onClick.AddListener(() => BuyRide(2));
        trailer4Button.onClick.AddListener(() => BuyRide(3));
    }
}
