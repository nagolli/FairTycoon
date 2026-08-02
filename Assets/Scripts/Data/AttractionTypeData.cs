using System.Collections.Generic;

public class CategoryDataPool
{
    public List<CategoryData> category { get; set; }
}

public class CategoryData
{
    public string id { get; set; }
    public Dictionary<string, string> label { get; set; }
    public double children { get; set; }
    public double teens { get; set; }
    public double adults { get; set; }
    public double elders { get; set; }
    public double defaultPrice { get; set; }
}