using System.Collections.Generic;

public class TownNameDataPool
{
    public List<TownNameData> lang { get; set; }
}

public class TownNameData
{
    public string id { get; set; }

    public Dictionary<string, string> labels { get; set; }

    public Dictionary<string, object> effects { get; set; }

    public CompoundNameData single { get; set; }

    public CompoundNameData prefix { get; set; }

    public CompoundNameData suffix { get; set; }

    public RulesData rules { get; set; }
}

public class CompoundNameData
{
    public float weight { get; set; }
    public List<string> items { get; set; }
}

public class RulesData
{
    public bool allowSingle { get; set; }
    public bool allowPrefixSuffix { get; set; }
    public bool avoidDuplicateWords { get; set; }
}