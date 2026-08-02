using System;
using System.Collections.Generic;

public class RandomEventDataPool
{
    public List<RandomEventData> randomEventPool { get; set; }
}

public class CountryEventDataPool
{
    public List<CountryEventData> countries { get; set; }
}

public class CountryEventData
{
    public string id { get; set; }

    public List<Event> nationalEvents { get; set; }
}

public class RandomEventData
{
    public string id { get; set; }

    public Dictionary<string, string> label { get; set; }

    public double probability { get; set; }
    public int minDurationDays { get; set; }
    public int maxDurationDays { get; set; }

    public int minTimesPerYear { get; set; }

    public int maxTimesPerYear { get; set; }

    public int minXYears { get; set; }

    public int maxXYears { get; set; }

    public AttendanceImpactData minAttendanceImpact { get; set; }
    public AttendanceImpactData maxAttendanceImpact { get; set; }
}

public class Event
{
    public string id { get; set; }

    public Dictionary<string, string> label { get; set; }

    public string startDate { get; set; }
    public int durationDays { get; set; }
    public int everyXYears { get; set; }

    public AttendanceImpactData attendanceImpact { get; set; }

    public static Event fromRandomEvent(RandomEventData randomEventData)
    {
        //Random month
        int month = UnityEngine.Random.Range(1, 13);
        //Random day of month
        int day = UnityEngine.Random.Range(1, DateTime.DaysInMonth(2026, month) + 1);
        //Format
        string startingDate = $"{day:00}-{month:00}";

        return new Event
        {
            id = randomEventData.id,
            label = randomEventData.label,
            startDate = startingDate,
            durationDays = UnityEngine.Random.Range(randomEventData.minDurationDays, randomEventData.maxDurationDays + 1),
            everyXYears = UnityEngine.Random.Range(randomEventData.minXYears, randomEventData.maxXYears + 1),
            attendanceImpact = new AttendanceImpactData
            {
                global = UnityEngine.Random.Range((float)randomEventData.minAttendanceImpact.global, (float)randomEventData.maxAttendanceImpact.global),
                children = UnityEngine.Random.Range((float)randomEventData.minAttendanceImpact.children, (float)randomEventData.maxAttendanceImpact.children),
                teens = UnityEngine.Random.Range((float)randomEventData.minAttendanceImpact.teens, (float)randomEventData.maxAttendanceImpact.teens),
                adults = UnityEngine.Random.Range((float)randomEventData.minAttendanceImpact.adults, (float)randomEventData.maxAttendanceImpact.adults),
                elders = UnityEngine.Random.Range((float)randomEventData.minAttendanceImpact.elders, (float)randomEventData.maxAttendanceImpact.elders),
                internationalTourism = UnityEngine.Random.Range((float)randomEventData.minAttendanceImpact.internationalTourism, (float)randomEventData.maxAttendanceImpact.internationalTourism),
                crime = UnityEngine.Random.Range((float)randomEventData.minAttendanceImpact.crime, (float)randomEventData.maxAttendanceImpact.crime)
            }
        };
    }
}

public class AttendanceImpactData
{
    public double global { get; set; }
    public double children { get; set; }
    public double teens { get; set; }
    public double adults { get; set; }
    public double elders { get; set; }
    public double internationalTourism { get; set; }
    public double crime { get; set; }
}