namespace MemorySearcher;

public class SearchResultManager
{
    public List<SearchResult> Results { get; private set; } = new();
    public DataType DataType { get; private set; } = DataType.Unknown;

    public bool HasResults => Results.Count > 0;

    public void SetResults(List<SearchResult> results, DataType dataType)
    {
        Results = results;
        DataType = dataType;
    }

    public void Clear()
    {
        Results.Clear();
        DataType = DataType.Unknown;
    }
}