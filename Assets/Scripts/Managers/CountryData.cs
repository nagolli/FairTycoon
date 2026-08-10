using System;
using System.Collections.Generic;
using System.Linq;
using Unity.VisualScripting;
using UnityEngine;

[Serializable]
public class Country
{
    public int seed;

    public int numTowns;
    public List<Town> towns = new();

    public WeatherData weatherModel;

    public double[,] roads;

    public int width;

    public int height;

    public Country(int _width, int _height)
    {
        width = _width;
        height = _height;
    }

    internal void addNationalEvents(CountryId countryId)
    {
        List<Event> nationalEvents = DataManager.getCountryEvents(countryId).nationalEvents.ToList();
        for (int i = 0; i < numTowns; i++)
        {
            for (int j = 0; j < nationalEvents.Count; j++)
            {
                {
                    towns[i].addTownEvent(nationalEvents[j]);
                }
            }
        }
    }

    internal void generatePopulations()
    {
        for (int i = 0; i < numTowns; i++)
        {
            towns[i].generatePopulation();
        }
    }

    private double distance(Town town1, Town town2)
    {
        return Math.Sqrt(Math.Pow(town1.x - town2.x, 2) + Math.Pow(town1.y - town2.y, 2));
    }

    internal void generateRoads(double steepness)
    {
        roads = new double[numTowns, numTowns];
        for (int i = 0; i < numTowns; i++)
        {
            for (int j = 0; j < numTowns; j++)
            {
                double baseDistance = distance(towns[i], towns[j]);
                double difficultyFactor = UnityEngine.Random.value * steepness;
                roads[i, j] = baseDistance * (1 + difficultyFactor);
                roads[j, i] = roads[i, j];
            }
        }
    }

    internal double distanceBetween(Town currentPlace, Town town)
    {
        int i = currentPlace.index; //CREAR Y SETEAR EN EL BUILDER
        int j = town.index;

        return roads[i, j];
    }

    internal void generateTownNames(CountryId countryId)
    {
        for (int i = 0; i < numTowns; i++)
        {
            towns[i].generateName(countryId, towns.Where(t => t.name != "").Select(t => t.name).ToList());
        }
    }

    internal void generateTownSlots()
    {
        for (int i = 0; i < numTowns; i++)
        {
            towns[i].generateSlots();
        }
    }

    internal void initiateSeed(int? seed = null)
    {
        int finalSeed = seed ?? Environment.TickCount;
        UnityEngine.Random.InitState(finalSeed);
    }

    internal void placeTowns(int width, int height, int maxAttempts)
    {
        for (int i = 0; i < numTowns; i++)
        {
            bool placed = false;
            int attempts = 0;

            while (!placed && attempts < maxAttempts)
            {
                float x = UnityEngine.Random.Range(0, width);
                float y = UnityEngine.Random.Range(0, height);

                towns[i].x = x;
                towns[i].y = y;

                placed = true;
                for (int j = 0; j < i; j++)
                {
                    if (distance(towns[i], towns[j]) < towns[i].minDistance || distance(towns[i], towns[j]) < towns[j].minDistance)
                    {
                        placed = false;
                        break;
                    }
                }
                attempts++;
            }

            if (!placed)
            {
                Debug.LogWarning($"Could not place town {i} after {maxAttempts} attempts.");

                for (int k = i; k < numTowns; k++)
                {
                    towns[k].index -= 1;
                }

                //Eliminar de la lista de pueblos si no se puede colocar
                towns.RemoveAt(i);
                //Ajuste de indices
                numTowns--;
                i--;
            }
        }
    }

    internal void setDemographics()
    {
        for (int i = 0; i < numTowns; i++)
        {
            towns[i].calculateDemographics();
        }
    }

    internal void setLocalEvents()
    {
        List<RandomEventData> randomEvents = DataManager.getGenericEvents().Values.ToList();
        for (int i = 0; i < numTowns; i++)
        {
            for (int j = 0; j < randomEvents.Count; j++)
            {
                if (UnityEngine.Random.value <= randomEvents[j].probability)
                {
                    Event newEvent = Event.fromRandomEvent(randomEvents[j]);
                    towns[i].addTownEvent(newEvent);
                }
            }
        }
    }

    internal void setMinTownDistances()
    {
        for (int i = 0; i < numTowns; i++)
        {
            towns[i].calculateMinDistance();
        }
    }

    internal void setNeighboringTowns()
    {
        //Recorrer todos los pueblos. Si otro pueblo esta a menos de 4 veces la distancia minima, son vecinos reciprocamente.
        for (int i = 0; i < numTowns; i++)
        {
            for (int j = 0; j < numTowns; j++)
            {
                if (i != j)
                {
                    double distance = this.distance(towns[i], towns[j]);
                    if (distance <= 2.5 * towns[i].minDistance && distance <= 2.5 * towns[j].minDistance)
                    {
                        towns[i].addNeighbor(towns[j]);
                        towns[j].addNeighbor(towns[i]);
                    }
                }
            }
        }
    }

    internal void setNumTowns(int minTowns, int maxTowns)
    {
        numTowns = UnityEngine.Random.Range(minTowns, maxTowns + 1);
        for (int i = 0; i < numTowns; i++)
        {
            towns.Add(new Town(this, i));
        }
    }

    internal void setTourismRates()
    {
        for (int i = 0; i < numTowns; i++)
        {
            towns[i].calculateTourismRates();
        }
    }

    internal void setTownsPolicies()
    {
        for (int i = 0; i < numTowns; i++)
        {
            towns[i].setPolicies();
        }
    }

    internal void setWeather(CountryId countryId)
    {
        weatherModel = DataManager.getCountryWeather(countryId);
    }
}