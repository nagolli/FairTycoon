using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using UnityEngine;

public class DayStats
{
    public double visitors { get; set; }
    public double income { get; set; }
    public double costs { get; set; }
    public List<AttractionItem> breakdowns { get; set; }
    public List<AttractionItem> malfunctions { get; set; }
    public Dictionary<AttractionItem, int> accidents { get; set; }
    public double fatigue { get; set; }
    public double reputation { get; set; }

    public DayStats()
    {
        reset();
    }

    public void reset()
    {
        visitors = 0;
        income = 0;
        costs = 0;
        fatigue = 0;
        reputation = 0;
        breakdowns = new List<AttractionItem>();
        malfunctions = new List<AttractionItem>();
        accidents = new Dictionary<AttractionItem, int>();
    }
}

public partial class GameLogic
{

    private DayStats stats { get; set; }

    public void nextDay()
    {
        stats.reset();
        //5 - Calcular visitantes para cada franja poblacional
        List<Town> towns = new List<Town> { currentPlace };
        towns.AddRange(currentPlace.neighbors.Values);
        Dictionary<Town, Dictionary<DemographicKeys, int>> visitors = getDayVisitorsByTown(attractions.Where((AttractionItem ride) => ride.hasEffect(RideEffects.localTourismBonus))
          .Sum((AttractionItem ride) => ride.getEffectValue(RideEffects.localTourismBonus)));

        List<AttractionItem> availableRides = new List<AttractionItem>();
        foreach (AttractionItem item in attractions)
        {
            switch (item.nextDayState)
            {
                case RideStates.Disassembled:
                    {
                        dissassembledRide(item);
                        break;
                    }
                case RideStates.Off:
                    {
                        closedRide(item);
                        break;
                    }
                case RideStates.Assembling:
                    {
                        inAssemblyRide(item, true);
                        break;
                    }

                case RideStates.Disassembling:
                    {
                        inAssemblyRide(item, false);
                        break;
                    }
                case RideStates.On:
                    {
                        onOpenedRide(item);
                        availableRides.Add(item);
                        break;
                    }
            }
        }

        Dictionary<VisitorState, Dictionary<AttractionItem, Dictionary<Town, Dictionary<DemographicKeys, int>>>> guests = initGuests(availableRides, towns, visitors);
        for (int i = 0; i < currentPlace.policies.openingHours * 60; i++)
        {
            guests = iterateMinute(guests, availableRides, towns, i, i / 60, currentPlace.policies.openingHours - 1);
        }

        //Limpiar final de dia
        cleanOnEndDay();
        generateNextDayWeather();
        updateGUI();
    }

    private void PrintDict(
        string mssg,
    Dictionary<VisitorState, Dictionary<AttractionItem, Dictionary<Town, Dictionary<DemographicKeys, int>>>> d)
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine(mssg);
        int sum = 0;
        foreach (var kvState in d)
        {
            sb.AppendLine($"VisitorState: {kvState.Key}");

            foreach (var kvAttraction in kvState.Value)
            {
                try
                {
                    sb.AppendLine($"  AttractionItem: {kvAttraction.Key.data.labels[CountryId.ES.ToString()]}");
                }
                catch
                {
                    sb.AppendLine($"  AttractionItem: NONE");
                }

                foreach (var kvTown in kvAttraction.Value)
                {
                    sb.AppendLine($"    Town: {kvTown.Key.name}");

                    foreach (var kvDemo in kvTown.Value)
                    {
                        sb.AppendLine($"      {kvDemo.Key}: {kvDemo.Value}");
                        sum += kvDemo.Value;
                    }
                }
            }
        }
        sb.AppendLine($"Total: {sum}");
        UnityEngine.Debug.Log(sb.ToString());
    }


    private Dictionary<VisitorState, Dictionary<AttractionItem, Dictionary<Town, Dictionary<DemographicKeys, int>>>> iterateMinute(Dictionary<VisitorState, Dictionary<AttractionItem, Dictionary<Town, Dictionary<DemographicKeys, int>>>> guestsPrev, List<AttractionItem> availableRides, List<Town> towns, int minute, int hour, int lastHour)
    {
        PrintDict("Init " + minute, guestsPrev);
        Dictionary<VisitorState, Dictionary<AttractionItem, Dictionary<Town, Dictionary<DemographicKeys, int>>>> result = initGuests(availableRides, towns);
        processIncoming(guestsPrev[VisitorState.incoming][AttractionItem.None], ref result, minute, hour, lastHour);
        //PrintDict("ProcessIncoming " + minute, result);
        processIdle(guestsPrev[VisitorState.idle][AttractionItem.None], ref result, hour, lastHour, availableRides);
        //PrintDict("ProcessIdle " + minute, result);
        processOnQueue(guestsPrev[VisitorState.queuing], ref result, minute);
        //PrintDict("ProcessOnQueue " + minute, result);
        processEntering(guestsPrev[VisitorState.enterRide], ref result);
        ///PrintDict("ProcessEntering " + minute, result);
        processOnRide(guestsPrev[VisitorState.onRide], ref result, minute);
        processLeaving(guestsPrev[VisitorState.leaving][AttractionItem.None], ref result);
        availableRides.RemoveAll(ride => ride.nextDayState != RideStates.On);
        UnityEngine.Debug.Log(availableRides.Count);
        //PrintDict("ProcessOnRide " + minute, result);
        return result;
    }

    private void processLeaving(Dictionary<Town, Dictionary<DemographicKeys, int>> dictionary, ref Dictionary<VisitorState, Dictionary<AttractionItem, Dictionary<Town, Dictionary<DemographicKeys, int>>>> result)
    {
        var to = result[VisitorState.leaving][AttractionItem.None];
        moveVisitors(ref dictionary, ref to, (a, b, c) => { });
    }

    private Dictionary<VisitorState, Dictionary<AttractionItem, Dictionary<Town, Dictionary<DemographicKeys, int>>>> initGuests(List<AttractionItem> availableRides, List<Town> towns)
    {
        return initGuests(availableRides, towns, NewTownMap(towns));
    }

    Dictionary<DemographicKeys, int> NewDemographics()
    {
        Dictionary<DemographicKeys, int> newDic = new Dictionary<DemographicKeys, int>();
        newDic.Add(DemographicKeys.children, 0);
        newDic.Add(DemographicKeys.teens, 0);
        newDic.Add(DemographicKeys.adults, 0);
        newDic.Add(DemographicKeys.elders, 0);
        return newDic;
    }
    Dictionary<Town, Dictionary<DemographicKeys, int>> NewTownMap(List<Town> towns)
    {
        return towns.ToDictionary(
            town => town,
            town => NewDemographics()
        );
    }

    private Dictionary<VisitorState, Dictionary<AttractionItem, Dictionary<Town, Dictionary<DemographicKeys, int>>>> initGuests(List<AttractionItem> availableRides, List<Town> towns, Dictionary<Town, Dictionary<DemographicKeys, int>> visitors)
    {

        Dictionary<VisitorState, Dictionary<AttractionItem, Dictionary<Town, Dictionary<DemographicKeys, int>>>> guests = new Dictionary<VisitorState,
            Dictionary<AttractionItem,
                Dictionary<Town, Dictionary<DemographicKeys, int>>>>();
        void InitNullRideState(VisitorState state)
        {
            guests[state] = new Dictionary<AttractionItem,
                Dictionary<Town, Dictionary<DemographicKeys, int>>>();

            guests[state][AttractionItem.None] = NewTownMap(towns);
        }
        void InitRideStates(VisitorState state)
        {
            guests[state] = new Dictionary<AttractionItem,
                Dictionary<Town, Dictionary<DemographicKeys, int>>>();

            foreach (var ride in availableRides)
                guests[state][ride] = NewTownMap(towns);
        }
        InitNullRideState(VisitorState.idle);
        InitNullRideState(VisitorState.leaving);
        // Estado incoming con datos reales
        guests[VisitorState.incoming] = new Dictionary<AttractionItem,
            Dictionary<Town, Dictionary<DemographicKeys, int>>>();
        guests[VisitorState.incoming][AttractionItem.None] = visitors;

        // Estados con rides
        InitRideStates(VisitorState.queuing);
        InitRideStates(VisitorState.enterRide);
        InitRideStates(VisitorState.onRide);
        InitRideStates(VisitorState.dead);
        return guests;
    }

    private void cleanOnEndDay()
    {
        // 1. Atracciones averiadas pasan a normal y destruidas se eliminan
        foreach (AttractionItem item in attractions)
        {
            if (item.nextDayState == RideStates.Destroyed)
            {
                eraseRide(item);
            }
        }
        foreach (AttractionItem item in attractions)
        {
            if (item.nextDayState == RideStates.Broken)
            {
                item.nextDayState = item.prevDayState;
            }
            else
            {
                item.prevDayState = item.nextDayState;
            }
        }
        /*
        // 2. Mostrar estadísticas del día
        showDailyStats({
            visitors: totalVisitorsToday,
            income: totalIncomeToday,
            costs: totalCostsToday,
            accidents: totalAccidentsToday,
            malfunctions: totalMalfunctionsToday,
            destroyed: totalDestroyedToday,
            fatigue: town.accumFatigue,
            reputation: town.reputation
        })
        */
        //Paso de día
        daysInPlace++;
        if (date.Day == 31 && date.Month == 12)
        {
            foreach (Town town in countryInfo.towns)
            {
                town.newYear();
            }
        }
        date = date.AddDays(1);
        if (date.Day == 1)
        {
            foreach (Town town in countryInfo.towns)
            {
                town.newMonth();
            }
        }
        foreach (Town town in countryInfo.towns)
        {
            town.newDay(town != currentPlace && !currentPlace.neighbors.Keys.Contains(town.name));
        }
    }
}

enum VisitorState
{
    incoming, idle, queuing, enterRide, onRide, leaving, dead
}
