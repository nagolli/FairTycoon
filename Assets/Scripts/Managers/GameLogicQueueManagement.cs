using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;


public partial class GameLogic
{

    private int isMinuteNextRide(AttractionItem ride, int minute)
    {
        double ridesPerMinute = ride.data.tripHour / 60;
        if (ridesPerMinute <= 0) return 0;

        double currentTotal = minute * ridesPerMinute;
        double previousTotal = (minute - 1) * ridesPerMinute;

        int currentTrips = (int)Math.Floor(currentTotal);
        int previousTrips = (int)Math.Floor(previousTotal);

        return currentTrips - previousTrips;
    }


    private void processOnRide(Dictionary<AttractionItem, Dictionary<Town, Dictionary<DemographicKeys, int>>> prev, ref Dictionary<VisitorState, Dictionary<AttractionItem, Dictionary<Town, Dictionary<DemographicKeys, int>>>> result, int minute)
    {
        foreach (AttractionItem ride in prev.Keys)
        {
            processOnRide(ride, prev[ride], minute, result);
        }
    }

    private void processOnRide(AttractionItem ride, Dictionary<Town, Dictionary<DemographicKeys, int>> prev, int minute, Dictionary<VisitorState, Dictionary<AttractionItem, Dictionary<Town, Dictionary<DemographicKeys, int>>>> result)
    {
        // La atracción ha dejado de funcionar durante este minuto.
        if (ride.nextDayState == RideStates.Broken)
        {
            foreach (Town town in prev.Keys)
            {
                foreach (DemographicKeys demography in prev[town].Keys)
                {
                    int q = prev[town][demography];

                    if (q <= 0)
                        continue;

                    result[VisitorState.idle][AttractionItem.None][town][demography] += q;

                    //prev[town][demography] = 0;
                }
            }

            return;
        }

        // La atracción ha sido destruida durante este minuto.
        if (ride.nextDayState == RideStates.Destroyed)
        {
            foreach (Town town in prev.Keys)
            {
                foreach (DemographicKeys demography in prev[town].Keys)
                {
                    int q = prev[town][demography];

                    if (q <= 0)
                        continue;

                    result[VisitorState.idle][AttractionItem.None][town][demography] += q;

                    //prev[town][demography] = 0;
                }
            }

            return;
        }
        // Funcionamiento normal
        bool ended = isMinuteNextRide(ride, minute) > 0;
        if (ended)
        {
            foreach (Town town in prev.Keys)
            {
                foreach (DemographicKeys demography in prev[town].Keys)
                {
                    result[VisitorState.idle][AttractionItem.None][town][demography] += prev[town][demography];
                }
            }
        }
        else
        {
            foreach (Town town in prev.Keys)
            {
                foreach (DemographicKeys demography in prev[town].Keys)
                {
                    result[VisitorState.onRide][ride][town][demography] += prev[town][demography];
                }
            }
        }
    }

    private void processEntering(Dictionary<AttractionItem, Dictionary<Town, Dictionary<DemographicKeys, int>>> prev, ref Dictionary<VisitorState, Dictionary<AttractionItem, Dictionary<Town, Dictionary<DemographicKeys, int>>>> result)
    {
        foreach (AttractionItem ride in prev.Keys)
        {
            processEntering(ride, prev[ride], result);
        }
    }

    private void processEntering(AttractionItem ride, Dictionary<Town, Dictionary<DemographicKeys, int>> prev, Dictionary<VisitorState, Dictionary<AttractionItem, Dictionary<Town, Dictionary<DemographicKeys, int>>>> result)
    {
        foreach (Town town in prev.Keys)
        {
            foreach (DemographicKeys demography in prev[town].Keys)
            {
                double moneyEarnt = prev[town][demography] * ride.currentPrice;
                money += moneyEarnt;
                stats.income += moneyEarnt;
                ride.UpdateBenefit(moneyEarnt);
                double totalFatigue = fatigueIncrease(ride, demography, town, prev[town][demography]);
                if (town == currentPlace)
                {
                    stats.fatigue += totalFatigue;
                }
                result[VisitorState.onRide][ride][town][demography] += prev[town][demography];
            }
        }
    }

    private void processOnQueue(Dictionary<AttractionItem, Dictionary<Town, Dictionary<DemographicKeys, int>>> prev, ref Dictionary<VisitorState, Dictionary<AttractionItem, Dictionary<Town, Dictionary<DemographicKeys, int>>>> result, int minute)
    {
        foreach (AttractionItem ride in prev.Keys)
        {
            processOnQueue(ride, prev[ride], minute, result);
        }
    }

    private void processOnQueue(
        AttractionItem ride,
        Dictionary<Town, Dictionary<DemographicKeys, int>> prev,
        int minute,
        Dictionary<VisitorState, Dictionary<AttractionItem, Dictionary<Town, Dictionary<DemographicKeys, int>>>> result)
    {
        // 1. Cuántos viajes terminan este minuto
        int trips = isMinuteNextRide(ride, minute);
        if (trips <= 0)
        {
            moveAllVisitorsFromTo(ref prev, ref result, ride, VisitorState.queuing, VisitorState.queuing, (a, b, c) => { });
            return;
        }

        // 2. Capacidad total este minuto
        int maxPerTrip = ride.data.guestTrip;
        int capacity = maxPerTrip * trips;

        // 3. Calcular total en cola (sumando todas las towns y demographics)
        int totalQueued = 0;
        foreach (var town in prev.Keys)
            foreach (var demo in prev[town].Keys)
                totalQueued += prev[town][demo];

        if (totalQueued <= 0)
        {
            moveAllVisitorsFromTo(ref prev, ref result, ride, VisitorState.queuing, VisitorState.queuing, (a, b, c) => { });
            return;
        }

        bool exit = false;
        // 4. Para cada town/demografía, calcular cuántos entran proporcionalmente
        foreach (var town in prev.Keys)
        {
            if (!exit)
                for (int i = 0; i < prev[town].Keys.Count; i++)
                {
                    var demo = prev[town].Keys.ToArray()[i];
                    if (!exit)
                    {
                        int queued = prev[town][demo];
                        if (queued <= 0)
                            continue;

                        // Proporción demográfica
                        double share = (double)queued / totalQueued;

                        // Cuántos deberían entrar según proporción
                        int entering = (int)Math.Round(share * capacity);

                        // No meter más de los que hay
                        entering = Math.Min(entering, queued);

                        // No meter más de la capacidad restante
                        entering = Math.Min(entering, capacity);

                        // Mover a enterRide
                        result[VisitorState.enterRide][ride][town][demo] += entering;
                        result[VisitorState.queuing][ride][town][demo] += queued - entering;

                        // Restar de la cola
                        prev[town][demo] -= entering;

                        // Reducir capacidad restante
                        capacity -= entering;

                        if (capacity <= 0)
                            exit = true;
                    }
                }
        }
        // Rellenar las plazas que hayan quedado libres
        if (capacity > 0 && !exit)
        {
            foreach (var town in prev.Keys)
            {
                if (!exit)
                    for (int i = 0; i < prev[town].Keys.Count; i++)
                    {
                        var demo = prev[town].Keys.ToArray()[i];
                        if (!exit)
                        {
                            if (capacity <= 0)
                            {
                                exit = true;
                                break;
                            }

                            int queued = prev[town][demo];

                            if (queued <= 0)
                                continue;

                            int entering = Math.Min(queued, capacity);

                            result[VisitorState.enterRide][ride][town][demo] += entering;
                            result[VisitorState.queuing][ride][town][demo] -= entering;
                            prev[town][demo] -= entering;

                            capacity -= entering;
                        }

                        if (capacity <= 0)
                            exit = true;
                    }
            }
        }
        if (capacity < maxPerTrip * trips)
        {
            double tripCost = ride.data.cost.trip * trips;
            money -= tripCost;
            ride.UpdateBenefit(-tripCost);
            stats.costs += tripCost;

            RideFunctionState state = checkMalfunctionOrAccident(ride);
            switch (state)
            {
                case RideFunctionState.ok:
                    break;
                case RideFunctionState.broken:
                    currentPlace.applyReputation(ReputationEffects.broken);
                    ride.nextDayState = RideStates.Broken;
                    moveAllVisitorsFromTo(ref result, ride, VisitorState.enterRide, VisitorState.idle, (DemographicKeys demography, Town town, int q) =>
                    {
                        double totalFatigue = fatigueIncrease(ride, demography, town, q);
                        if (town == currentPlace)
                        {
                            stats.fatigue += totalFatigue;
                        }
                        if (!stats.breakdowns.Contains(ride))
                            stats.breakdowns.Add(ride);

                    });
                    moveAllVisitorsFromTo(
                        ref result, ride, VisitorState.queuing, VisitorState.idle,
                        (DemographicKeys demography, Town town, int q) =>
                        {
                            double totalFatigue = fatigueIncrease(ride, demography, town, q);
                            if (town == currentPlace)
                                stats.fatigue += totalFatigue;
                        });
                    moveAllVisitorsFromTo(
                        ref result, ride, VisitorState.onRide, VisitorState.idle,
                        (DemographicKeys demography, Town town, int q) => { });
                    break;

                case RideFunctionState.malfunction:
                    moveAllVisitorsFromTo(ref result, ride, VisitorState.enterRide, VisitorState.idle, (DemographicKeys demography, Town town, int q) =>
                    {
                        double totalFatigue = fatigueIncrease(ride, demography, town, q);
                        if (town == currentPlace)
                        {
                            stats.fatigue += totalFatigue;
                        }
                        if (!stats.malfunctions.Contains(ride))
                            stats.malfunctions.Add(ride);

                    });
                    moveAllVisitorsFromTo(
                        ref result, ride, VisitorState.queuing, VisitorState.idle,
                        (DemographicKeys demography, Town town, int q) =>
                        {
                            double totalFatigue = fatigueIncrease(ride, demography, town, q);
                            if (town == currentPlace)
                                stats.fatigue += totalFatigue;
                        });
                    moveAllVisitorsFromTo(
                        ref result, ride, VisitorState.onRide, VisitorState.idle,
                        (DemographicKeys demography, Town town, int q) => { });
                    break;
                case RideFunctionState.destroyed:
                    currentPlace.applyReputation(ReputationEffects.accident);
                    ride.nextDayState = RideStates.Destroyed;
                    moveAllVisitorsFromTo(ref result, ride, VisitorState.enterRide, VisitorState.dead, (DemographicKeys demography, Town town, int q) =>
                    {
                        if (stats.accidents.ContainsKey(ride))
                        {
                            stats.accidents[ride] += q;
                        }
                        else
                        {
                            stats.accidents.Add(ride, q);
                        }
                    });
                    moveAllVisitorsFromTo(
                        ref result, ride, VisitorState.queuing, VisitorState.idle,
                        (DemographicKeys demography, Town town, int q) =>
                        {
                            double totalFatigue = fatigueIncrease(ride, demography, town, q);
                            if (town == currentPlace)
                                stats.fatigue += totalFatigue;
                        });
                    moveAllVisitorsFromTo(
                        ref result, ride, VisitorState.onRide, VisitorState.idle,
                        (DemographicKeys demography, Town town, int q) => { });
                    break;
            }
        }
    }

    private void moveAllVisitorsFromTo(ref Dictionary<VisitorState, Dictionary<AttractionItem, Dictionary<Town, Dictionary<DemographicKeys, int>>>> result, AttractionItem ride, VisitorState fromState, VisitorState toState, Action<DemographicKeys, Town, int> onMove)
    {
        var fromMap = (fromState == VisitorState.dead || fromState == VisitorState.idle || fromState == VisitorState.incoming || fromState == VisitorState.leaving) ? result[fromState][AttractionItem.None] : result[fromState][ride];
        var toMap = (toState == VisitorState.dead || toState == VisitorState.idle || toState == VisitorState.incoming || toState == VisitorState.leaving) ? result[toState][AttractionItem.None] : result[toState][ride];
        moveVisitors(ref fromMap, ref toMap, onMove);
    }

    private void moveAllVisitorsFromTo(ref Dictionary<Town, Dictionary<DemographicKeys, int>> origin, ref Dictionary<VisitorState, Dictionary<AttractionItem, Dictionary<Town, Dictionary<DemographicKeys, int>>>> result,
    AttractionItem ride, VisitorState fromState, VisitorState toState, Action<DemographicKeys, Town, int> onMove)
    {
        var fromMap = origin;
        var toMap = (toState == VisitorState.dead || toState == VisitorState.idle || toState == VisitorState.incoming || toState == VisitorState.leaving) ? result[toState][AttractionItem.None] : result[toState][ride];
        moveVisitors(ref fromMap, ref toMap, onMove);
    }

    private void moveVisitors(
        ref Dictionary<Town, Dictionary<DemographicKeys, int>> fromMap,
        ref Dictionary<Town, Dictionary<DemographicKeys, int>> toMap,
    Action<DemographicKeys, Town, int> onMove)
    {
        for (int j = 0; j < fromMap.Keys.Count; j++)
        {
            var town = fromMap.Keys.ToArray()[j];
            for (int i = 0; i < fromMap[town].Keys.Count; i++)
            {
                var demo = fromMap[town].Keys.ToArray()[i];
                int count = fromMap[town][demo];
                if (count <= 0)
                    continue;

                onMove(demo, town, fromMap[town][demo]);

                // mover
                toMap[town][demo] += count;

                // vaciar origen
                fromMap[town][demo] = 0;
            }
        }
    }
}
