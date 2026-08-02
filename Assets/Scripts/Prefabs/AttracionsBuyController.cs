using System;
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

    public static AttractionsBuyController Create(AttractionsBuyController prefab, MapGUIController parentController, Transform parent, bool visible = true)
    {
        if (Instance != null)
            return Instance;

        AttractionsBuyController controller = Instantiate(prefab, parent, false);
        if (!visible)
            controller.gameObject.SetActive(false);
        controller.parentController = parentController;

        return controller.GetComponent<AttractionsBuyController>();
    }

    private void Awake()
    {
        Instance = this;
        Initialize();
    }

    public void Toggle(GameLogic game)
    {
        if (panel.activeSelf)
        {
            Hide();
        }
        else
        {
            gameLogic = game;
            Show(game);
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
        }
        else
        {
            rideDescription.SetText(
                ride.labels[CountryId.ES.ToString()] + ":\n" +
                ride.cost.buy + "€\n" +
                String.Join(",", ride.tags) + "\n" +
                ride.description[CountryId.ES.ToString()]);
        }
    }

    private void UpdateCategoryDescription()
    {
        categoryDescription.SetText(DataManager.getAttractionType(selectedCategory).label[CountryId.ES.ToString()]);
    }

    private void BuyRide(int trailers)
    {
    }

    public void Show(GameLogic game)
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
        Debug.Log("Available rides: " + availableRides.Count);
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
    }
}
