using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public partial class GameLogic
{

    private Dictionary<Town, Dictionary<DemographicKeys, int>> getDayVisitorsByTown(double localTourismBonus)
    {
        Dictionary<Town, Dictionary<DemographicKeys, int>> result =
            new Dictionary<Town, Dictionary<DemographicKeys, int>>();

        var locDict = new Dictionary<DemographicKeys, int>
        {
            { DemographicKeys.children, getDayVisitorsFromTown(DemographicKeys.children, currentPlace) },
            { DemographicKeys.teens, getDayVisitorsFromTown(DemographicKeys.teens, currentPlace) },
            { DemographicKeys.adults, getDayVisitorsFromTown(DemographicKeys.adults, currentPlace) },
            { DemographicKeys.elders, getDayVisitorsFromTown(DemographicKeys.elders, currentPlace) }
        };

        stats.visitors += locDict[DemographicKeys.children] +
            locDict[DemographicKeys.teens] +
            locDict[DemographicKeys.adults] +
            locDict[DemographicKeys.elders];

        result.Add(currentPlace, locDict);

        Debug.Log("Visitantes este día: " + locDict[DemographicKeys.children] + " , " + locDict[DemographicKeys.teens] + " , " + locDict[DemographicKeys.adults] + " , " + locDict[DemographicKeys.elders]);

        Dictionary<string, Town> neighbors = currentPlace.neighbors;
        foreach (Town town in neighbors.Values)
        {
            //Si distance es 0, localTourismRate es 1.
            //Si distance es 4 * town.minDistance es 0.
            double distanceRate = 1.0 - (countryInfo.distanceBetween(currentPlace, town) / (4.0 * town.minDistance));
            double localTourismRate = Math.Min(1, distanceRate + localTourismBonus);
            var dict = new Dictionary<DemographicKeys, int>
        {
            { DemographicKeys.children, (int)Math.Round(getDayVisitorsFromTown(DemographicKeys.children, town ) * localTourismRate) },
            { DemographicKeys.teens,    (int)Math.Round(getDayVisitorsFromTown(DemographicKeys.teens, town ) * localTourismRate   ) },
            { DemographicKeys.adults,   (int)Math.Round(getDayVisitorsFromTown(DemographicKeys.adults, town) * localTourismRate  )   },
            { DemographicKeys.elders,   (int)Math.Round(getDayVisitorsFromTown(DemographicKeys.elders, town) * localTourismRate  )   }
        };

            result.Add(town, dict);
        }

        return result;
    }


    //Current town es el pueblo donde estan, fromTown de donde salen los visitantes 
    private int getDayVisitorsFromTown(DemographicKeys demographic, Town fromTown)
    {
        List<AttractionItem> openedRides = attractions.Where((AttractionItem ride) => ride.nextDayState == RideStates.On).ToList();
        double result = fromTown.getPopulation(demographic) * demographicInterest(demographic);
        result *= openedRides.Count > 0 ? 1 : 0;
        result *= 1 + attractions.Sum((AttractionItem ride) => ride.getAppeal(demographic)) / 2;    //expectationFactor -> Fama general     
        result *= 1 + openedRides.Sum((AttractionItem ride) => ride.getAppeal(demographic));        //expectationFactor -> Abiertas
        result *= Math.Max(0, 1 - fromTown.accumFatigue);                                           //Factor de fatiga
        result *= 1 + currentPlace.getTourismLevel(openedRides);                                    //Factor de turismo internacional
        result *= 1 - currentPlace.getCrimeLevel(openedRides);                                      //crimePenalty
        result *= getWeatherPenalty(weather.sky, weather.temp);
        result *= fromTown.reputation * 0.01;                                                        //town.reputation * 0.1 //La reputacion sube 1 al mes hasta un maximo de 100, si hay un accidente baja en 1, si una atraccion se destruye baja a 1
        return (int)Math.Round(result);
    }

    private double demographicInterest(DemographicKeys demographic)
    {
        if (demographic == DemographicKeys.adults) return 0.0125;
        if (demographic == DemographicKeys.elders) return 0.0125;
        if (demographic == DemographicKeys.children) return 0.05;
        if (demographic == DemographicKeys.teens) return 0.05;
        return 1;
    }

    private void processIncoming(Dictionary<Town, Dictionary<DemographicKeys, int>> prev, ref Dictionary<VisitorState, Dictionary<AttractionItem, Dictionary<Town, Dictionary<DemographicKeys, int>>>> result, int minute, int hour, int lastHour)
    {
        //Solo agregamos gente al inicio de cada hora por simplicidad
        if (minute == hour * 60)
        {
            double percentage;
            int horaCentral = lastHour / 2;
            if (hour == lastHour) percentage = 1;
            else if (hour < horaCentral)
            {
                int distancia = horaCentral - hour;
                percentage = Math.Pow(0.5, distancia);
            }
            else percentage = 0.5;

            foreach (Town town in prev.Keys)
                foreach (DemographicKeys demography in prev[town].Keys)
                {
                    int incoming = (int)(prev[town][demography] * percentage);
                    int staying = prev[town][demography] - incoming;
                    result[VisitorState.incoming][AttractionItem.None][town][demography] += staying;
                    result[VisitorState.idle][AttractionItem.None][town][demography] += incoming;
                }
        }
        else
        {
            foreach (Town town in prev.Keys)
                foreach (DemographicKeys demography in prev[town].Keys)
                    result[VisitorState.incoming][AttractionItem.None][town][demography] += prev[town][demography];
        }
    }


    private void processIdle(Dictionary<Town, Dictionary<DemographicKeys, int>> prev, ref Dictionary<VisitorState, Dictionary<AttractionItem, Dictionary<Town, Dictionary<DemographicKeys, int>>>> result, int hour, int lastHour, List<AttractionItem> availableRides)
    {
        foreach (Town town in prev.Keys)
            processIdle(prev[town], town, hour, lastHour, availableRides, ref result);
    }

    private void processIdle(
    Dictionary<DemographicKeys, int> prev,
    Town town,
    int hour,
    int lastHour,
    List<AttractionItem> availableRides,
    ref Dictionary<VisitorState,
        Dictionary<AttractionItem,
            Dictionary<Town,
                Dictionary<DemographicKeys, int>>>> result)
    {
        foreach (var demographicVisitors in prev)
        {
            var demographic = demographicVisitors.Key;
            int visitorsIdle = demographicVisitors.Value;

            var actions = DecideNextAction(demographic, visitorsIdle, hour, lastHour, availableRides, town);

            // 1. Guardar Leave
            result[VisitorState.leaving][AttractionItem.None][town][demographic] += (int)actions.Leave;
            int cont = (int)actions.Leave;

            // 2. Guardar elección de atracciones
            foreach (var choice in actions.ChooseAttraction)
            {
                result[VisitorState.queuing][choice.Item][town][demographic] += (int)choice.Visitors;
                cont += (int)choice.Visitors;
            }

            // 3. Guardar Idle
            result[VisitorState.idle][AttractionItem.None][town][demographic] += visitorsIdle - cont;
        }
    }


    private NextActionResult DecideNextAction(
    DemographicKeys demographic,
    int visitorsIdle,
    int currentHour,
    int closingHour,
    List<AttractionItem> attractions,
    Town town)
    {
        var actions = new NextActionResult();

        // 1. Probabilidad base de seguir Idle
        double idleBase = StatisticDistribution.clamp(0.05 + (0.01 * attractions.Count), 0.05, 0.25);

        // 2. Probabilidad de marcharse
        int hoursLeft = closingHour - currentHour;
        double leaveBase = StatisticDistribution.clamp(0.02 + (0.10 * (1 - (double)hoursLeft / closingHour)), 0.02, 0.30);

        // 3. Probabilidad de elegir atracción
        double chooseBase = 1.0 - idleBase - leaveBase;

        // 4. Ajustes por fatiga
        double fatiguePenalty = town.accumFatigue; // 0 → 1
        idleBase += fatiguePenalty * 0.10;
        leaveBase += fatiguePenalty * 0.15;
        chooseBase = Math.Max(0, 1.0 - idleBase - leaveBase);

        // 5. Ajustes por reputación
        idleBase *= 1.0 - town.reputation * 0.001;
        leaveBase *= 1.0 + (0.10 - town.reputation * 0.001);
        chooseBase *= 1.0 + town.reputation * 0.002;

        // 6. Ajustes por clima
        if (weather.sky != SkyState.normal)
        {
            leaveBase *= 1.10;
            if (weather.temp == Temperature.veryCold)
                leaveBase *= 1.10;
        }

        // Normalización
        double total = idleBase + leaveBase + chooseBase;
        idleBase /= total;
        leaveBase /= total;
        chooseBase /= total;

        // 7. Distribuir visitantes
        int visitorsIdleCount = (int)(visitorsIdle * idleBase);
        int visitorsLeaveCount = (int)(visitorsIdle * leaveBase);
        int visitorsChooseCount = visitorsIdle - visitorsLeaveCount - visitorsIdleCount;

        actions.StayIdle = visitorsIdleCount;
        actions.Leave = visitorsLeaveCount;

        // 8. Elegir atracción
        double totalWeight = 0;
        var weights = new List<(AttractionItem item, double weight)>();

        foreach (var item in attractions)
        {
            if (item.GetRideStatus() == RideStates.Broken || item.GetRideStatus() == RideStates.Destroyed)
                continue;

            double appeal = item.getAppeal(demographic, weather);
            double weight = appeal;
            weight *= appeal == 0 ? 0 : (1.0 - town.accumFatigue * (1.0 / appeal));

            weights.Add((item, weight));
            totalWeight += weight;
        }

        if (totalWeight > 0)
            foreach (var entry in weights)
            {
                double normalized = entry.weight / totalWeight;
                double assignedVisitors = visitorsChooseCount * normalized;

                actions.ChooseAttraction.Add(new AttractionChoice
                {
                    Item = entry.item,
                    Visitors = (int)assignedVisitors
                });
            }

        return actions;
    }
}

public class NextActionResult
{
    public int StayIdle { get; set; }
    public int Leave { get; set; }
    public List<AttractionChoice> ChooseAttraction { get; set; } = new();
}

public class AttractionChoice
{
    public AttractionItem Item { get; set; }
    public int Visitors { get; set; }
}