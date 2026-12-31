using Core.Algorithm;
using Core.Image.Processing;
using Core.Utility;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using Xunit;

namespace Core.Tests.Algorithm;

public class AlgorithmSingletonTests
{
    [Fact]
    public void AlgorithmSingleton_SelectedAlgorithm_IsNotSelected()
    {
        var algorithm = new AlgorithmSingleton();
        Assert.Null(algorithm.SelectedAlgorithm);
    }

    [Fact]
    public void AlgorithmSingleton_SelectedAlgorithm_ChangesCorrectly()
    {
        var algorithm = new AlgorithmSingleton();

        var initialEntry = algorithm.Entries.First();
        algorithm.SelectAlgorithm(initialEntry.Name);
        Assert.Equal(algorithm.SelectedAlgorithm, initialEntry);

        var anotherEntry = algorithm.Entries.Last();
        algorithm.SelectAlgorithm(anotherEntry.Name);
        Assert.Equal(anotherEntry, algorithm.SelectedAlgorithm);
    }

    [Fact]
    public void AlgorithmSingleton_SelectedAlgorithm_ReturnsNull_WhenAlgorithmIsIncorrect()
    {
        var algorithm = new AlgorithmSingleton();
        var incorrectName = "Nonexistent Algorithm";

        algorithm.SelectAlgorithm(incorrectName);

        Assert.Null(algorithm.SelectedAlgorithm);
    }
}
