using System;
using System.Collections.Generic;

public class AttractionDataPool
{
    public List<AttractionData> attractions { get; set; }
}

public class AttractionData
{
    public int id { get; set; }

    public string category { get; set; }

    public Dictionary<string, string> labels { get; set; }
    public List<string> availableInCountries { get; set; }

    public Dictionary<string, string> description { get; set; }

    public List<TrailerData> trailers { get; set; }

    public AppealData appeal { get; set; }

    public CostData cost { get; set; }

    public double expectedPrice { get; set; }

    public int guestTrip { get; set; }

    public double tripHour { get; set; }

    public double duration { get { return 60.0 / tripHour; } }

    public List<string> tags { get; set; }
}


public class AppealData
{
    public double children { get; set; }
    public double teens { get; set; }
    public double adults { get; set; }
    public double elders { get; set; }
}

public class TrailerData
{
    public int count { get; set; }
    public int installationTime { get; set; }
    public double reliability { get; set; }
    public double risk { get; set; }
}

public class CostData
{
    public double trip { get; set; }
    public double daily { get; set; }
    public double buy { get; set; }
}

public enum CategoriesKeys
{
    kids,
    moderate,
    thrilling,
    rollerCoaster,
    stall,
    services,
    spectacles
}

public enum DemographicKeys
{
    children,
    teens,
    adults,
    elders,
    mean,
    max,
    min,
    sum

}