using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[Serializable]
public class Town
{
    public string name = "";

    public int population;

    public float x;

    public float y;

    public double minDistance;

    static int maxPopulation = 10000000;
    static int normalPopulation = 3000;

    public Dictionary<string, Event> townEvents;

    public Dictionary<string, Town> neighbors;

    [NonSerialized]
    public Country country;

    public TourismRates tourismRates;

    public DemographicCount demographics;
    public Policies policies;

    public List<FairSlot> fairSlots;
    internal double accumFatigue; //De 0 a 1
    internal int reputation = 80; //De 0 a 100
    internal int index;

    public Town()
    {
        townEvents = new Dictionary<string, Event>();
        neighbors = new Dictionary<string, Town>();
        fairSlots = new List<FairSlot>();
    }
    public Town(Country parent, int ind)
    {
        country = parent;
        townEvents = new Dictionary<string, Event>();
        neighbors = new Dictionary<string, Town>();
        fairSlots = new List<FairSlot>();
        index = ind;
        Debug.Log("Town instance: " + this.GetHashCode());
    }

    public void addNeighbor(Town town)
    {
        if (!neighbors.ContainsKey(town.name))
        {
            neighbors.Add(town.name, town);
        }
    }

    public void calculateDemographics()
    {
        demographics = new DemographicCount(population);
    }

    public void calculateMinDistance()
    {
        double k = 0.2;
        minDistance = k * Math.Sqrt(population) * 10;
    }

    public void calculateTourismRates()
    {
        tourismRates = new TourismRates(this.population);
    }

    public void generateName(CountryId countryId, List<string> usedNames)
    {
        TownNameData townPool = DataManager.getTownNames(countryId);

        bool accomplishRules = false;
        int attempts = 0;
        const int maxAttempts = 50;

        string result = "";

        while (!accomplishRules && attempts < maxAttempts)
        {
            attempts++;

            int mode = StatisticDistribution.weightedRandom(
                (townPool.prefix.weight * (townPool.rules.allowPrefixSuffix ? 1 : 0), 2),
                (townPool.suffix.weight * (townPool.rules.allowPrefixSuffix ? 1 : 0), 1),
                (townPool.single.weight * (townPool.rules.allowSingle ? 1 : 0), 3));

            switch (mode)
            {
                case 1:
                    result = StatisticDistribution.chooseAny(townPool.prefix.items);

                    result = result.Replace("%p", "");
                    result = result.Replace("%s", ChooseFiltered(townPool.suffix.items, townPool.rules.avoidDuplicateWords, result));
                    result = result.Replace("%i", ChooseFiltered(townPool.single.items, townPool.rules.avoidDuplicateWords, result));
                    break;

                case 2:
                    result = StatisticDistribution.chooseAny(townPool.suffix.items);

                    result = result.Replace("%p", ChooseFiltered(townPool.prefix.items, townPool.rules.avoidDuplicateWords, result));
                    result = result.Replace("%s", "");
                    result = result.Replace("%i", ChooseFiltered(townPool.single.items, townPool.rules.avoidDuplicateWords, result));
                    break;

                case 3:
                    result = StatisticDistribution.chooseAny(townPool.single.items);

                    result = result.Replace("%p", ChooseFiltered(townPool.prefix.items, townPool.rules.avoidDuplicateWords, result));
                    result = result.Replace("%s", ChooseFiltered(townPool.suffix.items, townPool.rules.avoidDuplicateWords, result));
                    result = result.Replace("%i", "");
                    break;
            }

            result = CleanTokens(result);

            while (result.Contains("  "))
                result = result.Replace("  ", " ");

            result = result.Trim();

            accomplishRules =
                !string.IsNullOrWhiteSpace(result) &&
                !result.Contains("%p") &&
                !result.Contains("%s") &&
                !result.Contains("%i") &&
                !usedNames.Contains(result);
        }

        name = accomplishRules ? result : "Unnamed";
    }

    private string ChooseFiltered(List<string> items, bool avoidDuplicateWords, string value)
    {
        List<string> filtered = filterDuplicatedWords(items, avoidDuplicateWords, value);

        // Si el filtro deja la lista vacía, usar la original.
        if (filtered.Count == 0)
            filtered = items;

        return CleanTokens(StatisticDistribution.chooseAny(filtered));
    }

    private string CleanTokens(string value)
    {
        return value.Replace("%p", "")
                    .Replace("%s", "")
                    .Replace("%i", "");
    }

    private List<string> filterDuplicatedWords(List<string> items, bool avoidDuplicateWords, string value)
    {
        if (!avoidDuplicateWords)
            return items;

        HashSet<string> words = value
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Select(w => w.Trim().ToLowerInvariant())
            .ToHashSet();

        return items.Where(item =>
        {
            return !item
                .Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Select(w => w.Trim().ToLowerInvariant())
                .Any(words.Contains);
        }).ToList();
    }

    public void generatePopulation()
    {
        population = (int)Math.Round(StatisticDistribution.logNormal(normalPopulation, maxPopulation, 1));
    }

    public void generateSlots()
    {
        int numSlots = StatisticDistribution.weightedRandom((0.6, 2), (0.2, 1), (0.1, 3), (0.1, 4));
        for (int i = 0; i < numSlots; i++)
            fairSlots.Add(new FairSlot());
        int totalTrailers = (int)Math.Round(StatisticDistribution.normal(population * 0.015));
        int remaining = totalTrailers;
        for (int i = 0; i < fairSlots.Count - 1; i++)
        {
            int trailers = (int)Math.Round(
                StatisticDistribution.normal() * remaining);

            // Opcional: evitar negativos o excederse
            trailers = Math.Clamp(trailers, 0, remaining);

            fairSlots[i].trailers = trailers;
            remaining -= trailers;
        }
        fairSlots[^1].trailers = remaining;

        for (int i = numSlots - 1; i >= 0; i--)
        {
            if (fairSlots[i].trailers == 0)
            {
                fairSlots.RemoveAt(i);
            }
        }

    }

    public void setPolicies()
    {
        policies = new Policies(population);
    }

    public void addTownEvent(Event townEvent)
    {
        if (!townEvents.ContainsKey(townEvent.id))
        {
            townEvents.Add(townEvent.id, townEvent);
        }
    }

    public string getShortPopulation()
    {
        if (population > 1000000)
        {
            return Math.Round((double)population / 1000000f, 1).ToString() + "M";
        }
        if (population > 1000)
        {
            return Math.Round((double)population / 1000f, 1).ToString() + "K";
        }
        return population.ToString();
    }

    public double getCrimeLevel(List<AttractionItem> attractions)
    {
        return tourismRates.crime
        - attractions.Where((AttractionItem ride) => ride.hasEffect(RideEffects.crimeReduction))
        .Sum((AttractionItem ride) => ride.getEffectValue(RideEffects.crimeReduction));
    }

    public int getPopulation(DemographicKeys demographic)
    {
        int result = demographic switch
        {
            DemographicKeys.children => demographics.children,
            DemographicKeys.teens => demographics.teens,
            DemographicKeys.adults => demographics.adults,
            DemographicKeys.elders => demographics.elders,
            DemographicKeys.min => Math.Min(Math.Min(demographics.children, demographics.teens), Math.Min(demographics.adults, demographics.elders)),
            DemographicKeys.max => Math.Max(Math.Max(demographics.children, demographics.teens), Math.Max(demographics.adults, demographics.elders)),
            DemographicKeys.mean => (demographics.children + demographics.teens + demographics.adults + demographics.elders) / 4,
            DemographicKeys.sum => demographics.children + demographics.teens + demographics.adults + demographics.elders,
            _ => 0
        };
        return result;
    }

    public double getTourismLevel(List<AttractionItem> attractions)
    {
        return tourismRates.international
        + attractions.Where((AttractionItem ride) => ride.hasEffect(RideEffects.internationalTourismBonus))
        .Sum((AttractionItem ride) => ride.getEffectValue(RideEffects.internationalTourismBonus));
    }

    public void applyReputation(ReputationEffects effect)
    {
        if (effect == ReputationEffects.accident)
            reputation = 1;
        if (effect == ReputationEffects.broken)
            reputation -= 1;
        if (effect == ReputationEffects.nostalgy)
            reputation += 1;
    }

    public void newYear()
    {

    }

    public void newMonth()
    {
        applyReputation(ReputationEffects.nostalgy);
    }

    public void newDay(bool affectedByFair)
    {
        if (!affectedByFair)
        {
            double ratio = 0.01; //0.01 realista, 0.03 equilibrada, 0.05 arcade
            accumFatigue *= 1 - ratio;
        }
    }
}

public enum ReputationEffects
{
    nostalgy,
    broken,
    accident
}

public enum FeeType
{
    InstallationFee,
    DailyFee,
    ProfitFee,
    InstallationPerTrailerFee,
    DailyPerTrailerFee,
    InstallationPerSlotFee,
    DailyPerSlotFee,
}

[Serializable]
public class Policies
{
    public FeeType feeType;

    public double feeQuantity;
    public int openingHours;

    public Policies(int population)
    {
        feeType = StatisticDistribution.chooseAny(Enum.GetValues(typeof(FeeType)).Cast<FeeType>().ToList());
        feeQuantity = getFeeQuantity(feeType);
        openingHours = (int)Math.Round(StatisticDistribution.normal(4), 0) + 6;
    }

    private double getFeeQuantity(FeeType feeType)
    {
        switch (feeType)
        {
            case FeeType.InstallationFee: return UnityEngine.Random.Range(1000, 10000);
            case FeeType.DailyFee: return UnityEngine.Random.Range(100, 500);
            case FeeType.ProfitFee: return ((double)UnityEngine.Random.Range(5, 20)) / 100;
            case FeeType.InstallationPerTrailerFee: return UnityEngine.Random.Range(100, 200);
            case FeeType.InstallationPerSlotFee: return UnityEngine.Random.Range(100, 200);
            case FeeType.DailyPerSlotFee: return UnityEngine.Random.Range(10, 50);
            case FeeType.DailyPerTrailerFee: return UnityEngine.Random.Range(10, 50);
        }
        return 0;
    }
}

[Serializable]
public class TourismRates
{
    public double local; //Multiplicador a la generación de visitantes de otros pueblos
    public double international; //Multiplicador a la generación de visitantes
    public double crime; //Multiplicador negativo a la generación de visitantes

    public TourismRates(int population)
    {
        local = Math.Round(StatisticDistribution.normal(population * 0.00004), 3);
        international = Math.Round(StatisticDistribution.normal(population * 0.00002), 3);
        crime = Math.Round(StatisticDistribution.normal(population * 0.00003), 3);
    }
}

[Serializable]
public class DemographicCount
{
    public int adults;
    public int children;
    public int teens;
    public int elders;

    public DemographicCount(int population)
    {
        double adultsRate = StatisticDistribution.clamp(StatisticDistribution.normal(), 0.30, 0.65);
        double childrenRate = StatisticDistribution.clamp(StatisticDistribution.normal() * 0.5 * adultsRate, 0, 0.30);
        double teensRate = StatisticDistribution.clamp(StatisticDistribution.normal() * 0.5 * adultsRate, 0, 0.30);
        double totalRate = adultsRate + childrenRate + teensRate;
        if (totalRate > 1f)
        {
            adultsRate /= totalRate;
            childrenRate /= totalRate;
            teensRate /= totalRate;
        }
        adults = (int)Math.Round(adultsRate * population);
        children = (int)Math.Round(childrenRate * population);
        teens = (int)Math.Round(teensRate * population);
        int used = adults + children + teens;
        elders = Math.Max(0, population - used);
    }

}

[Serializable]
public class FairSlot
{
    public int trailers;
}