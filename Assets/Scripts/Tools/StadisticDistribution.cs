using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

static public class StatisticDistribution
{

    public static double normal(double mean = 0.5, double? stdDev = null)
    {
        // Box-Muller
        double u1 = 1 - UnityEngine.Random.value;
        double u2 = 1 - UnityEngine.Random.value;

        double z = Math.Sqrt(-2 * Math.Log(u1)) * Math.Cos(2 * Math.PI * u2);
        if (stdDev.HasValue)
        {
            return mean + z * stdDev.Value;
        }
        else
        {
            return mean + (z * mean / 10);
        }
    }

    public static T clamp<T>(T value, T min, T max)
    where T : IComparable<T>
    {
        if (value.CompareTo(min) <= 0) return min;
        if (value.CompareTo(max) >= 0) return max;
        return value;
    }

    public static double logNormal(double median = 0.25, double max = 1, double sigma = 0.6)
    {
        double u1 = 1 - UnityEngine.Random.value;
        double u2 = 1 - UnityEngine.Random.value;

        double z = Math.Sqrt(-2 * Math.Log(u1)) * Math.Cos(2 * Math.PI * u2);

        double value = Math.Exp(Math.Log(median) + sigma * z);

        return Math.Clamp(value, 0.0, max);
    }

    public static T weightedRandom<T>(params (double weight, T value)[] items)
    {
        double totalWeight = 0;

        foreach (var item in items)
            totalWeight += item.weight;

        double random = UnityEngine.Random.value * totalWeight;

        double accumulated = 0;

        foreach (var item in items)
        {
            accumulated += item.weight;
            if (random < accumulated)
                return item.value;
        }

        // Por errores de precisión
        return items[^1].value;
    }

    public static T chooseAny<T>(List<T> items)
    {
        return items[UnityEngine.Random.Range(0, items.Count)];
    }
}