using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public class AttractionsListController : MonoBehaviour
{
    public static AttractionsListController Instance { get; private set; }
    [SerializeField] private GameObject panel;

    [SerializeField] private Button CloseButton;
    [SerializeField] private Button BuyButton;


    [SerializeField] private Button DayButton;

    [SerializeField] private Button PlaceButton;

    [SerializeField] private Button HistoricButton;

    private BenefitTimeFrameKeys currentMode;

    private GameLogic gameLogic;
    private AttractionsBuyController referenceModal;
    private MapGUIController parentController;
    private StateDropdownManager globalState;
    [SerializeField] private Transform list;
    [SerializeField] private GameObject placeForGlobalState;

    public static AttractionsListController Create(AttractionsListController prefab, MapGUIController parentController, Transform parent, ref GameLogic game, AttractionsBuyController buyModalChild, bool visible = true)
    {

        if (Instance != null)
            return Instance;
        AttractionsListController controller = Instantiate(prefab, parent, false);
        if (!visible)
            controller.gameObject.SetActive(false);
        controller.referenceModal = buyModalChild;
        controller.parentController = parentController;
        controller.globalState = Instantiate(Resources.Load<StateDropdownManager>("UI/StateDropdown"), controller.placeForGlobalState.transform, true);
        controller.globalState.transform.localPosition = new Vector3(-333, 0, 0);
        controller.globalState.Initialize(game.GetRideStatus(), controller.OnOn, controller.OnOff, controller.OnDisassemble, controller.OnAssemble, controller.OnCancel, controller.onCloseDropdowns);
        return controller.GetComponent<AttractionsListController>();
    }

    public List<RideStates> OnOn() => Apply(ride => ride.onOn());
    public List<RideStates> OnOff() => Apply(ride => ride.onOff());
    public List<RideStates> OnAssemble() => Apply(ride => ride.onAssemble());
    public List<RideStates> OnDisassemble() => Apply(ride => ride.onDisassemble());
    public List<RideStates> OnCancel() => Apply(ride => ride.onCancel());

    private List<RideStates> Apply(Func<AttractionItem, RideStates[]> action)
    {
        foreach (var ride in gameLogic.GetAttractions())
            action(ride);

        var states = gameLogic.GetRideStatus();
        globalState.SetState(states);
        updateInfo();
        foreach (AttractionItem ride in listControllers.Keys)
        {
            listControllers[ride].setDropdownState(ride.nextDayState, ride.prevDayState);
        }
        return states;
    }


    private Dictionary<AttractionItem, AttractionListItemController> listControllers = new Dictionary<AttractionItem, AttractionListItemController>();
    private void CleanList()
    {
        listControllers = new Dictionary<AttractionItem, AttractionListItemController>();
        listControllers.Clear();

        foreach (Transform child in list)
        {
            Destroy(child.gameObject);
        }
    }


    private void FillList()
    {
        CleanList();
        GameObject prefab = Resources.Load<GameObject>("UI/ListAttractionItem");

        foreach (AttractionItem attraction in gameLogic.GetAttractions())
        {
            GameObject item = Instantiate(prefab, list);
            var controller = item.GetComponent<AttractionListItemController>();
            controller.Initialize(attraction, gameLogic, this);

            listControllers.Add(attraction, controller);
        }
    }

    private void closeStateDropdowns()
    {
        globalState.ClosePanel();

        foreach (var controller in listControllers.Values)
        {
            controller.closeDropdown();
        }
    }

    private void Awake()
    {
        Instance = this;
        CloseButton.onClick.RemoveAllListeners();
        BuyButton.onClick.RemoveAllListeners();
        CloseButton.onClick.AddListener(Hide);
        BuyButton.onClick.AddListener(() =>
        {
            referenceModal.Toggle(ref gameLogic);
            Hide();
        }
        );
        DayButton.onClick.AddListener(() =>
        {
            setMode(BenefitTimeFrameKeys.Daily);
        });
        PlaceButton.onClick.AddListener(() =>
        {
            setMode(BenefitTimeFrameKeys.Place);
        });
        HistoricButton.onClick.AddListener(() =>
        {
            setMode(BenefitTimeFrameKeys.Full);
        });
        if (gameLogic != null)
            FillList();
    }

    private void setMode(BenefitTimeFrameKeys mode)
    {
        currentMode = mode;
        foreach (AttractionListItemController item in GetComponentsInChildren<AttractionListItemController>(true))
        {
            item.setTimeframe(mode);
        }
    }

    private void updateInfo()
    {
        foreach (AttractionListItemController item in GetComponentsInChildren<AttractionListItemController>(true))
        {
            item.UpdateData(currentMode);
        }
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

    public void Show(ref GameLogic game)
    {
        gameLogic = game;
        panel.SetActive(true);
        updateGlobalState();
        FillList();
    }

    public void Hide()
    {
        panel.SetActive(false);
        closeStateDropdowns();
    }

    internal void updateGlobalState()
    {
        globalState.SetState(gameLogic.GetRideStatus());
    }

    internal int onCloseDropdowns()
    {
        globalState.ClosePanel();
        foreach (AttractionListItemController item in GetComponentsInChildren<AttractionListItemController>(true))
        {
            item.closeDropdown();
        }
        return 0;
    }
}