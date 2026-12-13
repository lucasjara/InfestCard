using System.Globalization;
using System.Text;

namespace InfestCard.ViewModels.Albums;

internal static class AlbumViewModelHelpers
{
    public static string NormalizeSearchText(string value)
    {
        var normalized = value.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(normalized.Length);

        foreach (var character in normalized)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark &&
                char.IsLetterOrDigit(character))
            {
                builder.Append(char.ToLowerInvariant(character));
            }
        }

        return builder.ToString();
    }

    public static IReadOnlyList<TPage> CreatePages<TItem, TPage>(
        IReadOnlyList<TItem> items,
        int pageSize,
        Func<TItem?[], TPage> createPage)
        where TItem : class
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pageSize);
        ArgumentNullException.ThrowIfNull(createPage);

        var pages = new List<TPage>((items.Count + pageSize - 1) / pageSize);
        for (var offset = 0; offset < items.Count; offset += pageSize)
        {
            var pageItems = new TItem?[pageSize];
            var count = Math.Min(pageSize, items.Count - offset);
            for (var index = 0; index < count; index++)
                pageItems[index] = items[offset + index];

            pages.Add(createPage(pageItems));
        }

        return pages;
    }

    public static void ToggleExclusiveMultiSelect<TFilter>(
        IReadOnlyCollection<TFilter> options,
        TFilter selectedOption,
        Func<TFilter, string> getName,
        Func<TFilter, bool> getIsSelected,
        Action<TFilter, bool> setIsSelected,
        string allOptionName,
        int maximumSelections = int.MaxValue)
        where TFilter : class
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maximumSelections);

        if (string.Equals(getName(selectedOption), allOptionName, StringComparison.OrdinalIgnoreCase))
        {
            foreach (var option in options)
                setIsSelected(option, ReferenceEquals(option, selectedOption));

            return;
        }

        var selectedSpecificOptions = options
            .Where(option => getIsSelected(option) &&
                !string.Equals(getName(option), allOptionName, StringComparison.OrdinalIgnoreCase))
            .ToArray();

        if (getIsSelected(selectedOption))
        {
            if (selectedSpecificOptions.Length > 1)
                setIsSelected(selectedOption, false);

            return;
        }

        if (selectedSpecificOptions.Length >= maximumSelections)
            return;

        var allOption = options.FirstOrDefault(option =>
            string.Equals(getName(option), allOptionName, StringComparison.OrdinalIgnoreCase));
        if (allOption is not null)
            setIsSelected(allOption, false);

        setIsSelected(selectedOption, true);
    }

    public static void ApplyExclusiveMultiSelect<TFilter>(
        IReadOnlyCollection<TFilter> options,
        IEnumerable<string> requestedNames,
        Func<TFilter, string> getName,
        Action<TFilter, bool> setIsSelected,
        string allOptionName,
        int maximumSelections = int.MaxValue)
        where TFilter : class
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maximumSelections);

        var availableNames = options
            .Select(getName)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var selectedNames = requestedNames
            .Where(availableNames.Contains)
            .Where(name => !string.Equals(name, allOptionName, StringComparison.OrdinalIgnoreCase))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(maximumSelections)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var option in options)
        {
            var isAllOption = string.Equals(
                getName(option),
                allOptionName,
                StringComparison.OrdinalIgnoreCase);
            setIsSelected(option, isAllOption
                ? selectedNames.Count == 0
                : selectedNames.Contains(getName(option)));
        }
    }
}

internal sealed class AlbumSearchDebouncer(TimeSpan delay) : IDisposable
{
    private readonly object syncLock = new();
    private CancellationTokenSource? pendingSearch;

    public async Task RunAsync(Action applySearch)
    {
        ArgumentNullException.ThrowIfNull(applySearch);

        var currentSearch = new CancellationTokenSource();
        lock (syncLock)
        {
            pendingSearch?.Cancel();
            pendingSearch = currentSearch;
        }

        try
        {
            await Task.Delay(delay, currentSearch.Token);
            lock (syncLock)
            {
                if (!ReferenceEquals(pendingSearch, currentSearch))
                    return;

                pendingSearch = null;
                applySearch();
            }
        }
        catch (OperationCanceledException) when (currentSearch.IsCancellationRequested)
        {
        }
        finally
        {
            lock (syncLock)
            {
                if (ReferenceEquals(pendingSearch, currentSearch))
                    pendingSearch = null;

                currentSearch.Dispose();
            }
        }
    }

    public void Dispose()
    {
        lock (syncLock)
        {
            pendingSearch?.Cancel();
            pendingSearch = null;
        }
    }
}
