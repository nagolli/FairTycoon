using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class AttractionListItemController : MonoBehaviour
{
    [SerializeField] private TMP_Text rideName;
    [SerializeField] private TMP_Text price;
    [SerializeField] private TMP_Text state;
    [SerializeField] private TMP_Text benefit;

    [SerializeField] private Button priceUp;

    [SerializeField] private Button priceDown;

    [SerializeField] private StateDropdownManager stateSelector;

    private BenefitTimeFrameKeys lastTimeframe;

    private AttractionItem attractionItem;

    private AttractionsListController parentModal;

    internal void Initialize(AttractionItem attraction, GameLogic gameLogic, AttractionsListController referenceModal, BenefitTimeFrameKeys timeframe = BenefitTimeFrameKeys.Daily)
    {
        attractionItem = attraction;
        CategoryData categoryData = DataManager.getAttractionType(attraction.data.category);
        lastTimeframe = timeframe;
        UpdateData(timeframe);
        stateSelector.Initialize(attraction.nextDayState, onOn, onOff, onDisassemble, onAssemble, onCancel, referenceModal.onCloseDropdowns);
        priceUp.onClick.AddListener(() =>
        {
            attraction.ChangeRidePrice(0.5);
            UpdateData(timeframe);
        });
        priceDown.onClick.AddListener(() =>
        {
            attraction.ChangeRidePrice(-0.5);
            UpdateData(timeframe);
        });
        parentModal = referenceModal;
    }

    public void setTimeframe(BenefitTimeFrameKeys timeframe)
    {
        lastTimeframe = timeframe;
        UpdateData(lastTimeframe);
    }

    private RideStates[] Apply(Func<RideStates[]> action)
    {
        var result = action();
        UpdateData(lastTimeframe);
        parentModal.updateGlobalState();
        return result;
    }


    private RideStates[] onOn() => Apply(attractionItem.onOn);
    private RideStates[] onOff() => Apply(attractionItem.onOff);
    private RideStates[] onDisassemble() => Apply(attractionItem.onDisassemble);
    private RideStates[] onAssemble() => Apply(attractionItem.onAssemble);
    private RideStates[] onCancel() => Apply(attractionItem.onCancel);


    public void UpdateData(BenefitTimeFrameKeys timeframe)
    {
        Debug.Log("Update Data " + attractionItem.nextDayState.ToString());
        rideName.text = attractionItem.data.labels[CountryId.ES.ToString()] + (attractionItem.numberInstance > 1 ? " " + attractionItem.numberInstance : "");
        price.text = attractionItem.currentPrice.ToString("N2") + " €";
        benefit.text = attractionItem.benefit[timeframe].ToString("N2") + " €";
        state.text = attractionItem.getCurrentStateString();

    }

    internal void closeDropdown()
    {
        stateSelector.ClosePanel();
    }

    internal void setDropdownState(RideStates nextState, RideStates prevState)
    {
        stateSelector.SetState(nextState, prevState);
    }
}