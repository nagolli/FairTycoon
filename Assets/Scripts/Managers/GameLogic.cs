using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json.Schema;
using NUnit.Framework;
using UnityEditor.PackageManager;
using UnityEngine;

public class GameOptions
{
    public int? seed { get; set; }
    public CountryId countryId { get; set; }
    public int width { get; set; }
    public int height { get; set; }
    public int minTowns { get; set; }
    public int maxTowns { get; set; }
    public double steepness { get; set; }

    public int startingMoney { get; set; }
}

public class Weather
{

    public SkyState sky = SkyState.normal;
    public Temperature temp = Temperature.normal;
}

[Serializable]
public class GameLogic
{

    public Country countryInfo;
    private CountryId country;
    public double money;

    public int daysInPlace;

    public DateTime date;

    public Town currentPlace;
    private List<AttractionItem> attractions = new List<AttractionItem>();
    private Weather weather = new Weather();

    public GameLogic(GameOptions options)
    {
        countryInfo = CountryGenerator.Generate(
            options.seed.HasValue ? options.seed.Value : null,
            options.countryId,
            options.width,
            options.height,
            options.minTowns,
            options.maxTowns,
            options.steepness);

        country = options.countryId;
        money = options.startingMoney;
        date = new DateTime(2001, 1, 1);
        currentPlace = StatisticDistribution.chooseAny(countryInfo.towns);
        daysInPlace = 1;

        Debug.Log(JsonUtility.ToJson(countryInfo, true));
    }

    public GameLogic()
    {

    }

    public void SetTestingValues()
    {
        DataManager.Load();
        GameOptions options = new GameOptions
        {
            seed = 0,
            countryId = CountryId.ES,
            width = 1000,
            height = 1000,
            minTowns = 1,
            maxTowns = 1,
            steepness = 0.5
        };
        countryInfo = CountryGenerator.Generate(
            options.seed.HasValue ? options.seed.Value : null,
            options.countryId,
            options.width,
            options.height,
            options.minTowns,
            options.maxTowns,
            options.steepness);
        money = 1000000;
        date = DateTime.Now;
        daysInPlace = 0;
        currentPlace = countryInfo.towns.First();
    }

    internal RideStates GetRideStatus(AttractionItem ride)
    {
        return ride.GetRideStatus();
    }

    internal List<RideStates> GetRideStatus()
    {
        return attractions.Select(ride => ride.GetRideStatus()).ToList();
    }

    internal void BuyRide(AttractionData attractionData, int trailers)
    {
        AttractionItem newRide = new AttractionItem(attractionData, trailers, attractions.Count(a => a.data.id == attractionData.id) + 1);
        attractions.Add(newRide);
        money -= newRide.data.cost.buy;
    }

    internal void eraseRide(AttractionItem item)
    {
        attractions.Remove(item);
    }

    public List<AttractionItem> GetAttractions()
    {
        return attractions;
    }

    public void nextDay()
    {
        //5 - Calcular visitantes para cada franja poblacional
        var visitors = getDayVisitorsByTown(attractions.Where((AttractionItem ride) => ride.hasEffect(RideEffects.localTourismBonus))
          .Sum((AttractionItem ride) => ride.getEffectValue(RideEffects.localTourismBonus)));

        Debug.Log("LAUNCHING NEXT DAY");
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
                        break;
                    }
            }
        }
        //Limpiar final de dia
        generateNextDayWeather();
        cleanOnEndDay();
    }

    private void generateNextDayWeather()
    {
        GlobalWeatherRules rules = DataManager.getGlobalWeatherRules();
        WeatherData countryWeather = DataManager.getCountryWeather(country);
        generateNextDaySky(rules, countryWeather);
        generateNextDayHeat(rules, countryWeather);
    }

    private ClimateBand GetBandForDate(DateTime date, WeatherData countryWeather)
    {
        foreach (var band in countryWeather.climateBands)
            if (band.Contains(date, date.Year))
                return band;
        return null;
    }

    private void generateNextDaySky(GlobalWeatherRules rules, WeatherData countryWeather)
    {
        if (UnityEngine.Random.value < rules.continuity.samePrecipitationAsYesterday)
            return;
        else
        {
            ClimateBand band = GetBandForDate(date, countryWeather);
            float r = UnityEngine.Random.value;

            if (r < band.precipitationProb.sunny)
                weather.sky = SkyState.normal;
            else if (r < band.precipitationProb.sunny + band.precipitationProb.lightRain)
                weather.sky = SkyState.rain;
            else
                weather.sky = SkyState.heavyRain;
        }
    }

    private void generateNextDayHeat(GlobalWeatherRules rules, WeatherData countryWeather)
    {
        if (UnityEngine.Random.value < rules.continuity.sameTemperatureAsYesterday)
            return;
        else
        {
            ClimateBand band = GetBandForDate(date, countryWeather);
            float r = UnityEngine.Random.value;

            if (r < band.temperatureProb.extremelyHot)
                weather.temp = Temperature.veryHot;
            else if (r < band.temperatureProb.extremelyHot + band.temperatureProb.hot)
                weather.temp = Temperature.hot;
            else if (r < band.temperatureProb.extremelyHot + band.temperatureProb.hot + band.temperatureProb.normal)
                weather.temp = Temperature.normal;
            else if (r < band.temperatureProb.extremelyHot + band.temperatureProb.hot + band.temperatureProb.normal + band.temperatureProb.cold)
                weather.temp = Temperature.cold;
            else
                weather.temp = Temperature.veryCold;
        }


    }

    private void inAssemblyRide(AttractionItem item, bool toMounted)
    {
        double maintenanceCost = item.data.cost.daily;
        money -= maintenanceCost;
        item.UpdateBenefit(-maintenanceCost);
        RideFunctionState state = checkMalfunctionOrAccident(item);
        switch (state)
        {
            case RideFunctionState.ok:
                item.assemblyDays -= 1;
                if (toMounted && item.firstBuild)
                    fatigueBuildDecrease(item);
                if (item.assemblyDays == 0)
                {
                    item.firstBuild = false;
                    item.nextDayState = toMounted ? RideStates.Off : RideStates.Disassembling;
                }
                break;
            case RideFunctionState.malfunction:
                break;
            case RideFunctionState.broken:
                item.nextDayState = RideStates.Broken;
                if (toMounted)
                    fatigueBuildIncrease(item);
                break;
            case RideFunctionState.destroyed:
                eraseRide(item);
                if (toMounted)
                {
                    fatigueBuildIncrease(item);
                    fatigueBuildIncrease(item);
                }
                break;
        }
    }


    private RideFunctionState checkMalfunctionOrAccident(AttractionItem item)
    {
        bool isMalfunction = UnityEngine.Random.value > item.trailers.reliability;
        bool isBroken = UnityEngine.Random.value < item.trailers.risk;
        bool isDestroyed = isBroken && UnityEngine.Random.value < item.trailers.risk;
        return isDestroyed ? RideFunctionState.destroyed : isBroken ? RideFunctionState.broken : isMalfunction ? RideFunctionState.malfunction : RideFunctionState.ok;
    }


    // Una atraccion desmontada no genera ninguno efecto, es gratis tenerla en standby
    private void dissassembledRide(AttractionItem item) { }

    // Una atraccion cerrada genera agotamiento pasivamente
    private void closedRide(AttractionItem item)
    {
        fatigueBuildIncrease(item);
    }

    private void onOpenedRide(AttractionItem item)
    {

    }

    //Al montar una atraccion en un pueblo la primera vez, reduce la fatiga
    private void fatigueBuildDecrease(AttractionItem item)
    {
        double baseFatigue = 0.0005 * item.getAppeal(DemographicKeys.mean);
        currentPlace.accumFatigue = Math.Max(0, currentPlace.accumFatigue - baseFatigue);
    }

    //Cada día que la atraccion esta montada pero cerrada
    private void fatigueBuildIncrease(AttractionItem item)
    {   // 1 infantil, 2 moderada, 3 thrilling, 4 coaster, 2 espectáculo, 1 puesto, 1 servicio
        int sizeFactor = item.getCategory() switch
        {
            CategoriesKeys.kids => 1,
            CategoriesKeys.services => 0,
            CategoriesKeys.stall => 1,
            CategoriesKeys.moderate => 2,
            CategoriesKeys.thrilling => 2,
            CategoriesKeys.rollerCoaster => 2,
            _ => 0
        };
        double baseFatigue = 0.00002 * sizeFactor;
        currentPlace.accumFatigue = Math.Min(1, currentPlace.accumFatigue + baseFatigue);
    }

    //Cada vez que alguien se monta en una atracción, aplica fatiga
    private void fatigueIncrease(AttractionItem item, DemographicKeys demographic)
    {
        double baseFatigue = 0.000001 * (1 / item.getAppeal(demographic));

        double modifier = 1.0;

        if (demographic == DemographicKeys.children && item.hasEffect(RideEffects.fatigueReductionChildren))
        {
            modifier *= item.getEffectValue(RideEffects.fatigueReductionChildren);
        }
        if (demographic == DemographicKeys.teens && item.hasEffect(RideEffects.fatigueReductionTeens))
        {
            modifier *= item.getEffectValue(RideEffects.fatigueReductionTeens);
        }
        if (demographic == DemographicKeys.adults && item.hasEffect(RideEffects.fatigueReductionAdults))
        {
            modifier *= item.getEffectValue(RideEffects.fatigueReductionAdults);
        }
        if (demographic == DemographicKeys.elders && item.hasEffect(RideEffects.fatigueReductionElders))
        {
            modifier *= item.getEffectValue(RideEffects.fatigueReductionElders);
        }

        double fatigue = baseFatigue * modifier;
        currentPlace.accumFatigue = Math.Min(1, currentPlace.accumFatigue + fatigue);
    }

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

        locDict.Add(
            DemographicKeys.sum,
            locDict[DemographicKeys.children] +
            locDict[DemographicKeys.teens] +
            locDict[DemographicKeys.adults] +
            locDict[DemographicKeys.elders]
        );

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
            dict.Add(
                DemographicKeys.sum,
                dict[DemographicKeys.children] +
                dict[DemographicKeys.teens] +
                dict[DemographicKeys.adults] +
                dict[DemographicKeys.elders]
            );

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
        result *= fromTown.reputation * 0.1;                                                        //town.reputation * 0.1 //La reputacion sube 1 al año hasta un maximo de 10, si hay un accidente baja en 2, si una atraccion se destruye baja a 0
        return (int)Math.Round(result);
    }

    private double demographicInterest(DemographicKeys demographic)
    {
        if (demographic == DemographicKeys.adults) return 0.125;
        if (demographic == DemographicKeys.elders) return 0.125;
        if (demographic == DemographicKeys.children) return 0.05;
        if (demographic == DemographicKeys.teens) return 0.05;
        return 1;
    }

    private double getWeatherPenalty(SkyState sky, Temperature temp)
    {
        double coveredBonus = attractions.Where((AttractionItem ride) => ride.hasEffect(RideEffects.rainPenaltyBonus))
          .Sum((AttractionItem ride) => ride.getEffectValue(RideEffects.rainPenaltyBonus));
        double xCoveredBonus = attractions.Where((AttractionItem ride) => ride.hasEffect(RideEffects.heavyRainPenaltyBonus))
        .Sum((AttractionItem ride) => ride.getEffectValue(RideEffects.heavyRainPenaltyBonus));
        double refreshingBonus = attractions.Where((AttractionItem ride) => ride.hasEffect(RideEffects.coldBonus))
          .Sum((AttractionItem ride) => ride.getEffectValue(RideEffects.coldBonus));
        double xRefreshingBonus = attractions.Where((AttractionItem ride) => ride.hasEffect(RideEffects.extremelyColdBonus))
        .Sum((AttractionItem ride) => ride.getEffectValue(RideEffects.extremelyColdBonus));
        double heatingBonus = attractions.Where((AttractionItem ride) => ride.hasEffect(RideEffects.hotBonus))
          .Sum((AttractionItem ride) => ride.getEffectValue(RideEffects.hotBonus));
        double xHeatingBonus = attractions.Where((AttractionItem ride) => ride.hasEffect(RideEffects.extremelyHotBonus))
        .Sum((AttractionItem ride) => ride.getEffectValue(RideEffects.extremelyHotBonus));

        double modifier = 1;
        if (sky == SkyState.heavyRain) modifier += -0.4 + xCoveredBonus;
        if (sky == SkyState.rain) modifier += -0.2 + coveredBonus;
        if (temp == Temperature.veryCold) modifier += -0.3 + xHeatingBonus;
        if (temp == Temperature.veryHot) modifier += -0.3 + xRefreshingBonus;
        if (temp == Temperature.cold) modifier += heatingBonus;
        if (temp == Temperature.hot) modifier += refreshingBonus;

        return modifier;
    }

    private void cleanOnEndDay()
    {
        // 1. Purgar máquina de estados
        /*for demographic in visitorStates:

            visitorStates[demographic].incoming = 0

            visitorStates[demographic].idle = 0

            visitorStates[demographic].queueing = 0

            visitorStates[demographic].onRidePay = 0

            visitorStates[demographic].onRide = 0

            visitorStates[demographic].leaving = 0
    */
        // 2. Atracciones averiadas pasan a normal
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
        // 3. Mostrar estadísticas del día
        showDailyStats({
            visitors: totalVisitorsToday,
            income: totalIncomeToday,
            costs: totalCostsToday,
            accidents: totalAccidentsToday,
            malfunctions: totalMalfunctionsToday,
            destroyed: totalDestroyedToday,
            fatigue: town.accumFatigue,
            expectation: townExpectation,
            reputation: town.reputation
        })
        */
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

public enum SkyState
{
    rain,
    heavyRain,
    normal
}

public enum Temperature
{
    normal,
    cold,
    hot,
    veryCold,
    veryHot
}
