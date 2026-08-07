using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Newtonsoft.Json;

public static class DataManager
{
    private static Dictionary<int, AttractionData> attractions;
    private static Dictionary<string, CategoryData> attractionTypes;
    private static Dictionary<string, TagData> attractionTags;
    private static GlobalWeatherRules globalWeatherRules;
    private static Dictionary<string, CountryEventData> countryEventsData;
    private static Dictionary<string, WeatherData> countryWeather;

    private static Dictionary<string, RandomEventData> genericEvents;
    private static Dictionary<string, TownNameData> townNames;
    private static TextAsset gameExample;

    private static bool loaded = false;
    public static void Load()
    {
        if (!loaded)
        {
            LoadAttractionsData();
            LoadAttractionTypeData();
            LoadTagData();
            LoadCountryEventData();
            LoadWeatherData();
            LoadGenericEventData();
            LoadTownNameData();
            gameExample = Resources.Load<TextAsset>("Data/gameExample");
            loaded = true;
        }
    }

    #region attractions

    private static void LoadAttractionsData()
    {
        TextAsset file = Resources.Load<TextAsset>("Data/attractionPool");
        AttractionDataPool attractionPool = JsonConvert.DeserializeObject<AttractionDataPool>(file.text);
        attractions = attractionPool.attractions.ToDictionary(a => a.id);
    }

    public static IReadOnlyDictionary<int, AttractionData> getAttractions()
    {
        return attractions;
    }

    public static List<string> seeAttractions()
    {
        return attractions.Keys.Select(id => id + ": " + attractions[id].labels.GetValueOrDefault("ES")).ToList();
    }

    public static AttractionData getAttraction(int attractionId)
    {
        return attractions.GetValueOrDefault(attractionId);
    }

    #endregion

    #region attractionTags

    private static void LoadTagData()
    {
        TextAsset file = Resources.Load<TextAsset>("Data/attractionTags");
        TagDataPool tagPool = JsonConvert.DeserializeObject<TagDataPool>(file.text);
        attractionTags = tagPool.tags.ToDictionary(t => t.id);
    }

    public static IReadOnlyDictionary<string, TagData> getAttractionTags()
    {
        return attractionTags;
    }

    public static List<string> seeAttractionTags()
    {
        return attractionTags.Keys.ToList();
    }

    public static TagData getAttractionTag(string tagId)
    {
        return attractionTags.GetValueOrDefault(tagId);
    }

    #endregion

    #region townNames

    private static void LoadTownNameData()
    {
        TextAsset file = Resources.Load<TextAsset>("Data/townNamePool");
        TownNameDataPool townNamePool = JsonConvert.DeserializeObject<TownNameDataPool>(file.text);
        townNames = townNamePool.lang.ToDictionary(t => t.id);
    }

    public static IReadOnlyDictionary<string, TownNameData> getTownNames()
    {
        return townNames;
    }

    public static List<string> seeTownLanguages()
    {
        return townNames.Keys.ToList();
    }

    public static TownNameData getTownNames(CountryId langId)
    {
        return townNames.GetValueOrDefault(langId.ToString());
    }

    #endregion

    #region countryWeather

    private static void LoadWeatherData()
    {
        TextAsset file = Resources.Load<TextAsset>("Data/countryWeather");
        WeatherDataPool weatherPool = JsonConvert.DeserializeObject<WeatherDataPool>(file.text);
        countryWeather = weatherPool.countries.ToDictionary(w => w.id);
        globalWeatherRules = weatherPool.globalRules;
    }

    public static IReadOnlyDictionary<string, WeatherData> getCountryWeather()
    {
        return countryWeather;
    }

    public static List<string> seeCountryWeather()
    {
        return countryWeather.Keys.ToList();
    }

    public static WeatherData getCountryWeather(CountryId weatherId)
    {
        return countryWeather.GetValueOrDefault(weatherId.ToString());
    }

    public static GlobalWeatherRules getGlobalWeatherRules()
    {
        return globalWeatherRules;
    }

    #endregion

    #region nationalEvents

    private static void LoadCountryEventData()
    {
        TextAsset file = Resources.Load<TextAsset>("Data/countryEventsPool");
        CountryEventDataPool eventPool = JsonConvert.DeserializeObject<CountryEventDataPool>(file.text);
        countryEventsData = eventPool.countries.ToDictionary(e => e.id);
    }

    public static IReadOnlyDictionary<string, CountryEventData> getCountryEvents()
    {
        return countryEventsData;
    }

    public static List<string> seeCountryEvents()
    {
        return countryEventsData.Keys.ToList();
    }

    public static CountryEventData getCountryEvents(CountryId countryId)
    {
        return countryEventsData.GetValueOrDefault(countryId.ToString());
    }

    #endregion

    #region genericEvents

    private static void LoadGenericEventData()
    {
        TextAsset file = Resources.Load<TextAsset>("Data/genericEventsPool");
        RandomEventDataPool eventPool = JsonConvert.DeserializeObject<RandomEventDataPool>(file.text);
        genericEvents = eventPool.randomEventPool.ToDictionary(e => e.id);
    }

    public static IReadOnlyDictionary<string, RandomEventData> getGenericEvents()
    {
        return genericEvents;
    }

    public static List<string> seeGenericEvents()
    {
        return genericEvents.Keys.ToList();
    }

    public static RandomEventData getGenericEvent(string eventId)
    {
        return genericEvents.GetValueOrDefault(eventId);
    }

    #endregion

    #region attractionTypes

    private static void LoadAttractionTypeData()
    {
        TextAsset file = Resources.Load<TextAsset>("Data/attractionTypes");
        CategoryDataPool typePool = JsonConvert.DeserializeObject<CategoryDataPool>(file.text);
        attractionTypes = typePool.category.ToDictionary(c => c.id);
    }

    public static IReadOnlyDictionary<string, CategoryData> getAttractionTypes()
    {
        return attractionTypes;
    }

    public static List<string> seeAttractionTypes()
    {
        return attractionTypes.Keys.ToList();
    }

    public static CategoryData getAttractionType(string typeId)
    {
        return attractionTypes.GetValueOrDefault(typeId);
    }

    public static CategoryData getAttractionType(AttractionData data)
    {
        return attractionTypes.GetValueOrDefault(data.category);
    }

    #endregion
}