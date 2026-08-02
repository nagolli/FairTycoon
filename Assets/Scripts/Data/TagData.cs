using System.Collections.Generic;

public class TagDataPool
{
    public List<TagData> tags { get; set; }
}

public class TagData
{
    public string id { get; set; }

    public Dictionary<string, string> labels { get; set; }

    public Dictionary<string, object> effects { get; set; }
}