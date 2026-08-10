using System;
using System.Collections.Generic;
using System.Linq;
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
public partial class GameLogic
{

    public Country countryInfo;
    private CountryId country;
    public double money;

    public int daysInPlace;

    public DateTime date;

    public Town currentPlace;
    private List<AttractionItem> attractions = new List<AttractionItem>();

    public GameLogic(GameOptions options)
    {
        stats = new DayStats();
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
        updateGUI();
        Debug.Log(JsonUtility.ToJson(countryInfo, true));
    }

    public GameLogic()
    {
        stats = new DayStats();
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
            steepness = 0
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
        updateGUI();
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

}