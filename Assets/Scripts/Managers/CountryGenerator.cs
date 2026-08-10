using UnityEngine;

public static class CountryGenerator
{
    public static Country Generate(
        int? seed,
        CountryId countryId,
        int width,
        int height,
        int minTowns,
        int maxTowns,
        double steepness
        )
    {
        Country country = new Country(width, height);
        country.initiateSeed(seed.HasValue ? seed.Value : null);
        country.setNumTowns(minTowns, maxTowns);
        country.generatePopulations();
        country.setMinTownDistances();
        country.placeTowns(width, height, 50);
        country.generateRoads(steepness);
        country.generateTownNames(countryId);
        country.setNeighboringTowns();
        country.generateTownSlots();
        country.setTownsPolicies();
        country.setDemographics();
        country.setTourismRates();
        country.setLocalEvents();
        country.addNationalEvents(countryId);
        country.setWeather(countryId);
        return country;
    }
}
