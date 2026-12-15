using InfestCard.ViewModels.Albums;

namespace InfestCard.Tests;

public class AlbumViewModelHelpersTests
{
    [Theory]
    [InlineData("Pokémon", "pokemon")]
    [InlineData("A-B C_12", "abc12")]
    public void NormalizeSearchText_RemovesDiacriticsAndSeparators(string value, string expected)
    {
        Assert.Equal(expected, AlbumViewModelHelpers.NormalizeSearchText(value));
    }

    [Fact]
    public void CreatePages_CreatesFixedSizePagesAndPadsLastPage()
    {
        var items = Enumerable.Range(1, 10).Select(number => number.ToString()).ToArray();

        var pages = AlbumViewModelHelpers.CreatePages(
            items,
            9,
            pageItems => pageItems);

        Assert.Equal(2, pages.Count);
        Assert.Equal(Enumerable.Range(1, 9).Select(number => number.ToString()), pages[0].OfType<string>());
        Assert.Equal("10", Assert.Single(pages[1].OfType<string>()));
        Assert.Equal(8, pages[1].Count(item => item is null));
    }

    [Fact]
    public void ToggleExclusiveMultiSelect_ExcludesAllAndHonorsSelectionLimit()
    {
        var options = new[]
        {
            new TestFilter("All", true),
            new TestFilter("One"),
            new TestFilter("Two"),
            new TestFilter("Three")
        };

        Toggle(options, options[1], maximumSelections: 2);
        Toggle(options, options[2], maximumSelections: 2);
        Toggle(options, options[3], maximumSelections: 2);

        Assert.False(options[0].IsSelected);
        Assert.True(options[1].IsSelected);
        Assert.True(options[2].IsSelected);
        Assert.False(options[3].IsSelected);

        Toggle(options, options[0], maximumSelections: 2);

        Assert.True(options[0].IsSelected);
        Assert.All(options.Skip(1), option => Assert.False(option.IsSelected));
    }

    [Fact]
    public void ApplyExclusiveMultiSelect_UsesAllForEmptyOrInvalidSelections()
    {
        var options = new[]
        {
            new TestFilter("All"),
            new TestFilter("One"),
            new TestFilter("Two")
        };

        Apply(options, ["missing"]);

        Assert.True(options[0].IsSelected);
        Assert.All(options.Skip(1), option => Assert.False(option.IsSelected));

        Apply(options, ["All", "Two", "One"]);

        Assert.False(options[0].IsSelected);
        Assert.True(options[1].IsSelected);
        Assert.True(options[2].IsSelected);
    }

    private static void Toggle(
        IReadOnlyCollection<TestFilter> filters,
        TestFilter selected,
        int maximumSelections) =>
        AlbumViewModelHelpers.ToggleExclusiveMultiSelect(
            filters,
            selected,
            filter => filter.Name,
            filter => filter.IsSelected,
            (filter, isSelected) => filter.IsSelected = isSelected,
            "All",
            maximumSelections);

    private static void Apply(
        IReadOnlyCollection<TestFilter> filters,
        IEnumerable<string> selectedNames) =>
        AlbumViewModelHelpers.ApplyExclusiveMultiSelect(
            filters,
            selectedNames,
            filter => filter.Name,
            (filter, isSelected) => filter.IsSelected = isSelected,
            "All");

    private sealed class TestFilter(string name, bool isSelected = false)
    {
        public string Name { get; } = name;

        public bool IsSelected { get; set; } = isSelected;
    }
}
