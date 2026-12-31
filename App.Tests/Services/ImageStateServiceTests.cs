using App.Services;
using Core.Utility;
using Xunit;

namespace App.Tests.Services;

public class ImageStateServiceTests
{
    private readonly ImageStateService _state = new();

    [Fact]
    public void ImageStateService_InitialState_IsEmpty()
    {
        Assert.Null(_state.FileMetadata);
        Assert.Null(_state.ImageMetadata);
    }

    [Fact]
    public void SetFileMetadata_NewFile_RaisesChangedOnce()
    {
        var file = new FileMetadata();
        var changes = new List<FileMetadata?>();
        _state.Changed += () => changes.Add(_state.FileMetadata);

        _state.SetFileMetadata(file);

        Assert.Same(file, Assert.Single(changes));
    }

    [Fact]
    public void SetFileMetadata_SecondFile_ReplacesFirstFile()
    {
        var second = new FileMetadata();
        _state.SetFileMetadata(new FileMetadata());
        _state.SetFileMetadata(second);
        Assert.Same(second, _state.FileMetadata);
    }

    [Fact]
    public void SetImageMetadata_ValidImage_StoresImage()
    {
        var result = new ImageMetadata();

        _state.SetImageMetadata(result);

        Assert.Same(result, _state.ImageMetadata);
    }

    [Fact]
    public void Clear_ResetsMetadata_BeforeChangedEvent()
    {
        _state.SetFileMetadata(new FileMetadata());
        _state.SetImageMetadata(new ImageMetadata());
        int calls = 0;
        _state.Changed += () =>
        {
            calls++;
            Assert.Null(_state.FileMetadata);
            Assert.Null(_state.ImageMetadata);
        };

        _state.Clear();
        Assert.Equal(1, calls);
    }

    [Fact]
    public void NotifyResultsChanged_RaisesOnlyResultsChanged()
    {
        int fileChanges = 0;
        int resultChanges = 0;
        _state.Changed += () => fileChanges++;
        _state.ResultsChanged += () => resultChanges++;

        _state.NotifyResultsChanged();

        Assert.Equal(1, resultChanges);
        Assert.Equal(0, fileChanges);
    }
}
