using Avalonia.Platform.Storage;
using LostieLauncher.Services;

namespace LostieLauncher.Tests.Services;

public class FolderPickerTests
{
    private readonly IStorageProvider _storageProvider = Substitute.For<IStorageProvider>();

    [Fact]
    public async Task PickFolderAsync_WithAnExistingInitialDirectory_StartsThereAndReturnsTheSelection()
    {
        var initial = Folder("C:/Games");
        var selected = Folder("D:/Other games");
        _storageProvider.TryGetFolderFromPathAsync(Arg.Any<Uri>()).Returns(Task.FromResult<IStorageFolder?>(initial));
        Selects(selected);

        var path = await FolderPicker.PickFolderAsync(_storageProvider, @"C:\Games");

        path.ShouldBe(@"D:\Other games");
        await _storageProvider.Received(1).OpenFolderPickerAsync(Arg.Is<FolderPickerOpenOptions>(options => options.SuggestedStartLocation == initial && !options.AllowMultiple));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(@"C:\missing")]
    public async Task PickFolderAsync_WithoutAnExistingInitialDirectory_StillOpens(string? initialDirectory)
    {
        _storageProvider.TryGetFolderFromPathAsync(Arg.Any<Uri>()).Returns(Task.FromResult<IStorageFolder?>(null));
        Selects(Folder("D:/Games"));

        var path = await FolderPicker.PickFolderAsync(_storageProvider, initialDirectory);

        path.ShouldBe(@"D:\Games");
        await _storageProvider.Received(1).OpenFolderPickerAsync(Arg.Is<FolderPickerOpenOptions>(options => options.SuggestedStartLocation == null));
    }

    [Fact]
    public async Task PickFolderAsync_WhenCancelled_ReturnsNothing()
    {
        Selects();

        (await FolderPicker.PickFolderAsync(_storageProvider, null)).ShouldBeNull();
    }

    [Fact]
    public async Task PickFolderAsync_WithAFolderWithoutLocalPath_ReturnsNothing()
    {
        var folder = Substitute.For<IStorageFolder>();
        folder.Path.Returns(new Uri("content://documents/tree"));
        Selects(folder);

        (await FolderPicker.PickFolderAsync(_storageProvider, null)).ShouldBeNull();
    }

    private void Selects(params IStorageFolder[] folders) =>
        _storageProvider.OpenFolderPickerAsync(Arg.Any<FolderPickerOpenOptions>()).Returns(Task.FromResult<IReadOnlyList<IStorageFolder>>(folders));

    private static IStorageFolder Folder(string path)
    {
        var folder = Substitute.For<IStorageFolder>();
        folder.Path.Returns(new Uri($"file:///{path}"));
        return folder;
    }
}
