using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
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


[Serializable]
public class GameLogic
{

    public Country countryInfo;

    public int money;

    public int daysInPlace;

    public DateTime date;

    public Town currentPlace;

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
        daysInPlace = 5;
        currentPlace = countryInfo.towns.First();
    }

}
