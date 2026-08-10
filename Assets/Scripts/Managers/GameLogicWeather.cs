using System;
using System.Linq;


public class Weather
{

    public SkyState sky = SkyState.normal;
    public Temperature temp = Temperature.normal;
}

public partial class GameLogic
{
    private Weather weather = new Weather();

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

    public static double getWeatherPenalty(AttractionItem ride, SkyState sky, Temperature temp)
    {
        double coveredBonus = ride.hasEffect(RideEffects.rainPenaltyBonus)
          ? ride.getEffectValue(RideEffects.rainPenaltyBonus) : 0;
        double xCoveredBonus = ride.hasEffect(RideEffects.heavyRainPenaltyBonus)
        ? ride.getEffectValue(RideEffects.heavyRainPenaltyBonus) : 0;
        double refreshingBonus = ride.hasEffect(RideEffects.coldBonus)
          ? ride.getEffectValue(RideEffects.coldBonus) : 0;
        double xRefreshingBonus = ride.hasEffect(RideEffects.extremelyColdBonus)
        ? ride.getEffectValue(RideEffects.extremelyColdBonus) : 0;
        double heatingBonus = ride.hasEffect(RideEffects.hotBonus)
          ? ride.getEffectValue(RideEffects.hotBonus) : 0;
        double xHeatingBonus = ride.hasEffect(RideEffects.extremelyHotBonus)
        ? ride.getEffectValue(RideEffects.extremelyHotBonus) : 0;

        double modifier = 1;
        if (sky == SkyState.heavyRain) modifier += -0.4 + xCoveredBonus;
        if (sky == SkyState.rain) modifier += -0.2 + coveredBonus;
        if (temp == Temperature.veryCold) modifier += -0.3 + xHeatingBonus;
        if (temp == Temperature.veryHot) modifier += -0.3 + xRefreshingBonus;
        if (temp == Temperature.cold) modifier += heatingBonus;
        if (temp == Temperature.hot) modifier += refreshingBonus;

        return modifier;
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
