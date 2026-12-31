using Core.Algorithm;
using Xunit;

namespace Core.Tests.Algorithm;

public class AlgorithmCollectionTests
{
    private readonly AlgorithmSingleton _algorithms = new();

    [Fact]
    public void AlgorithmSingleton_Entries_HaveUniqueIds() =>
        Assert.Distinct(_algorithms.Entries.Select(entry => entry.Id));

    [Fact]
    public void AlgorithmSingleton_Add_AppendsEntry()
    {
        var entry = new AlgorithmEntry("Test", "", (AlgorithmId)99);
        int initialCount = _algorithms.Entries.Count;

        bool added = _algorithms.Add(entry);

        Assert.True(added);
        Assert.Equal(initialCount + 1, _algorithms.Entries.Count);
        Assert.Equal(entry, _algorithms.Entries.Last());
    }

    [Fact]
    public void AlgorithmSingleton_Remove_KeepsOtherSelection()
    {
        var selected = _algorithms.Entries.First();
        var other = _algorithms.Entries.Last();
        _algorithms.SelectAlgorithm(selected.Name);

        Assert.True(_algorithms.Remove(other.Name));
        Assert.DoesNotContain(other, _algorithms.Entries);
        Assert.Equal(selected, _algorithms.SelectedAlgorithm);
    }

    [Fact]
    public void AlgorithmSingleton_Remove_ReturnsFalseForUnknownName() =>
        Assert.False(_algorithms.Remove("missing"));

    [Fact]
    public void AlgorithmSingleton_SelectAlgorithm_RaisesSelectionChanged()
    {
        var expected = _algorithms.Entries.First();
        var events = new List<AlgorithmEntry?>();
        _algorithms.SelectionChanged += () => events.Add(_algorithms.SelectedAlgorithm);
        _algorithms.SelectAlgorithm(expected.Name);

        Assert.Equal(expected, Assert.Single(events));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AlgorithmSingleton_RemoveSelected_ClearsSelection(bool clearAll)
    {
        string name = _algorithms.Entries.First().Name;
        _algorithms.SelectAlgorithm(name);
        int calls = 0;
        _algorithms.SelectionChanged += () => calls++;

        if (clearAll)
        {
            _algorithms.Clear();
            Assert.Empty(_algorithms.Entries);
        }
        else
        {
            Assert.True(_algorithms.Remove(name));
        }

        Assert.Null(_algorithms.SelectedAlgorithm);
        Assert.Equal(1, calls);
    }
}
