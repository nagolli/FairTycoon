using System;
using System.Collections.Generic;

public class WeatherDataPool
{
    public GlobalWeatherRules globalRules { get; set; }
    public List<WeatherData> countries { get; set; }
}

public class WeatherData
{
    public string id { get; set; }

    public List<ClimateBand> climateBands { get; set; }

}

public class ClimateBand
{
    public string from { get; set; }
    public string to { get; set; }

    public TemperatureData temperatureProb { get; set; }

    public PrecipitationData precipitationProb { get; set; }

    public bool Contains(DateTime date, int year = 2000)
    {
        DateTime f = ParseDate(from, year);
        DateTime t = ParseDate(to, year);
        DateTime d = new DateTime(year, date.Month, date.Day);

        if (f <= t)
            return d >= f && d <= t;
        else
            return d >= f || d <= t; // bandas que cruzan año nuevo
    }

    private DateTime ParseDate(string s, int year = 2000)
    {
        var parts = s.Split('-');
        int day = int.Parse(parts[0]);
        int month = int.Parse(parts[1]);
        return new DateTime(year, month, day);
    }
}

public class TemperatureData
{
    public double extremelyHot { get; set; }
    public double hot { get; set; }
    public double normal { get; set; }
    public double cold { get; set; }
    public double extremelyCold { get; set; }
}

public class PrecipitationData
{
    public double sunny { get; set; }
    public double lightRain { get; set; }
    public double heavyRain { get; set; }
}

public class GlobalWeatherRules
{
    public Combination1Rules combinationRules { get; set; }
    public ContinuationRules continuity { get; set; }
}

public class ContinuationRules
{
    public double sameTemperatureAsYesterday { get; set; }
    public double samePrecipitationAsYesterday { get; set; }
}

public class Combination1Rules
{
    public Combination2Rules extremelyHot { get; set; }
    public Combination2Rules hot { get; set; }
    public Combination2Rules normal { get; set; }
    public Combination2Rules cold { get; set; }
    public Combination2Rules extremelyCold { get; set; }
}


public class Combination2Rules
{
    public string lightRain { get; set; }
    public string heavyRain { get; set; }
    public string sunny { get; set; }
}