using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;


public enum BenefitTimeFrameKeys
{
    Daily,
    Place,
    Full
}

public enum RideStates
{
    On,
    Off,
    Disassembled,
    Disassembling,
    Assembling,
    Broken,
    Destroyed
}

public enum RideActions
{
    Open,
    Close,
    Disassemble,
    Assemble,
    Cancel
}

public class AttractionItem
{
    public AttractionData data;
    public TrailerData trailers;
    public RideStates nextDayState;
    public RideStates prevDayState;
    public double currentPrice;
    public Dictionary<BenefitTimeFrameKeys, double> benefit;
    internal bool firstBuild;
    internal int assemblyDays = 0;

    public int numberInstance { get; set; }

    public AttractionItem(AttractionData attractionData, int trailersItem, int numberInstance)
    {
        data = attractionData;
        trailers = attractionData.trailers[trailersItem];
        this.numberInstance = numberInstance;
        nextDayState = RideStates.Disassembled;
        prevDayState = RideStates.Disassembled;
        benefit = new Dictionary<BenefitTimeFrameKeys, double>
        {
            { BenefitTimeFrameKeys.Daily, 0 },
            { BenefitTimeFrameKeys.Place, 0 },
            { BenefitTimeFrameKeys.Full, 0 }
        };
        currentPrice = DataManager.getAttractionType(attractionData).defaultPrice;
    }

    private AttractionItem() { }

    public void UpdateBenefit(double value)
    {
        benefit[BenefitTimeFrameKeys.Full] += value;
        benefit[BenefitTimeFrameKeys.Place] += value;
        benefit[BenefitTimeFrameKeys.Daily] = value;
    }

    public RideStates[] onOn()
    {
        if (nextDayState == RideStates.Off)
            nextDayState = RideStates.On;
        return new RideStates[] { nextDayState, prevDayState };
    }

    public RideStates[] onOff()
    {
        if (nextDayState == RideStates.On)
            nextDayState = RideStates.Off;
        return new RideStates[] { nextDayState, prevDayState };
    }

    public RideStates[] onDisassemble()
    {
        if (nextDayState == RideStates.On || nextDayState == RideStates.Off || nextDayState == RideStates.Assembling)
        {
            if (nextDayState == RideStates.Assembling)
                assemblyDays = trailers.installationTime - assemblyDays;
            else
                assemblyDays = trailers.installationTime;
            nextDayState = RideStates.Disassembling;
            if (assemblyDays == 0)
                nextDayState = RideStates.Disassembled;
        }
        return new RideStates[] { nextDayState, prevDayState };
    }

    public RideStates[] onAssemble()
    {
        if (nextDayState == RideStates.Disassembled || nextDayState == RideStates.Disassembling)
        {
            if (nextDayState == RideStates.Disassembling)
                assemblyDays = trailers.installationTime - assemblyDays;
            else
                assemblyDays = trailers.installationTime;
            nextDayState = RideStates.Assembling;
            if (assemblyDays == 0) nextDayState = RideStates.Off;
        }
        return new RideStates[] { nextDayState, prevDayState };
    }

    public RideStates[] onCancel()
    {
        nextDayState = prevDayState;
        return new RideStates[] { nextDayState, prevDayState };
    }

    public RideStates GetRideStatus()
    {
        return nextDayState;
    }

    internal void ChangeRidePrice(double v)
    {
        currentPrice += v;
        if (currentPrice < 0)
            currentPrice = 0;
    }


    internal bool hasEffect(RideEffects effect)
    {
        Dictionary<RideEffects, double> effects = GetRideEffects();
        return effects.Keys.Contains(effect);
    }

    internal double getEffectValue(RideEffects effect)
    {
        Dictionary<RideEffects, double> effects = GetRideEffects();
        return effects[effect];

    }

    internal double getAppeal(DemographicKeys demographic)
    {
        double result = demographic switch
        {
            DemographicKeys.children => data.appeal.children,
            DemographicKeys.teens => data.appeal.teens,
            DemographicKeys.adults => data.appeal.adults,
            DemographicKeys.elders => data.appeal.elders,
            DemographicKeys.min => Math.Min(Math.Min(data.appeal.children, data.appeal.teens), Math.Min(data.appeal.adults, data.appeal.elders)),
            DemographicKeys.max => Math.Max(Math.Max(data.appeal.children, data.appeal.teens), Math.Max(data.appeal.adults, data.appeal.elders)),
            DemographicKeys.mean => (data.appeal.children + data.appeal.teens + data.appeal.adults + data.appeal.elders) / 4,
            DemographicKeys.sum => data.appeal.children + data.appeal.teens + data.appeal.adults + data.appeal.elders,
            _ => 0
        };
        return result;
    }

    internal double getAppeal(DemographicKeys demographic, Weather weather)
    {
        double globalBonus = hasEffect(RideEffects.globalAppealBonus)
          ? getEffectValue(RideEffects.globalAppealBonus) : 0;
        return (getAppeal(demographic) + globalBonus) * GameLogic.getWeatherPenalty(this, weather.sky, weather.temp);
    }

    internal object getCategory()
    {
        CategoriesKeys result = data.category switch
        {
            "kids" => CategoriesKeys.kids,
            "services" => CategoriesKeys.services,
            "stall" => CategoriesKeys.stall,
            "moderate" => CategoriesKeys.moderate,
            "thrilling" => CategoriesKeys.thrilling,
            "rollerCoaster" => CategoriesKeys.rollerCoaster,
            _ => CategoriesKeys.services
        };
        return result;
    }

    private Dictionary<RideEffects, double> GetRideEffects()
    {
        return data.tags
            .Select(DataManager.getAttractionTag)
            .SelectMany(info => info.effects)
            .GroupBy(e => (RideEffects)Enum.Parse(typeof(RideEffects), e.Key))
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Value));
    }

    internal string getCurrentStateString()
    {
        switch (nextDayState)
        {
            case RideStates.On: return "Abierto";
            case RideStates.Off: return "Cerrado";
            case RideStates.Disassembled: return "Desmontado";
            case RideStates.Disassembling: return "Desmontando (" + assemblyDays + " días)";
            case RideStates.Assembling: return "Montando (" + assemblyDays + " días)";
            case RideStates.Broken: return "Averiado";
        }
        return "";
    }

    public static readonly AttractionItem None = new AttractionItem();
}

public enum RideEffects
{
    fatigueReductionElders,
    fatigueReductionAdults,
    fatigueReductionTeens,
    fatigueReductionChildren,
    localTourismBonus,
    internationalTourismBonus,
    hotBonus,
    extremelyHotBonus,
    coldBonus,
    extremelyColdBonus,
    rainPenaltyBonus,
    heavyRainPenaltyBonus,
    priceTolerance,
    fatigueDoubleChance,
    fatigueNoConsumeChance,
    fatigueInverseChance,
    globalAppealBonus,
    crimeReduction,
    accidentPenaltyReduction
}

enum RideFunctionState
{
    ok,
    malfunction,
    broken,
    destroyed
}