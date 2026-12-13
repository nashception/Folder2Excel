using Folder2Excel.Data;
using Folder2Excel.Models;
using Microsoft.UI.Xaml.Input;

namespace Folder2Excel.Views;

public sealed partial class ReadPage : Page
{
    private InventoryDatabase Database =>
        ((App)Application.Current).Database;

    private IReadOnlyList<FileCategory> _categories = [];
    private bool _updatingFilters;

    private const int PageSize = 100;
    private int _currentOffset;
    private bool _isLoading;
    private long _totalResults;
    private int _currentPage = 1;
    
    private sealed record CategoryFilterOption(Guid? Id, string Name);

    private sealed record DriveFilterOption(string? Name, string DisplayName);

    public ReadPage()
    {
        InitializeComponent();
        EmptyStateText.Text = "Select a filter or enter a search term to browse files.";
        EmptyStateText.Visibility = Visibility.Visible;
        Loaded += async (_, _) => await LoadCategoriesAsync();
    }

    private async Task LoadCategoriesAsync()
    {
        _updatingFilters = true;

        try
        {
            var categories = await Database.GetCategoriesAsync();
            var drives = await Database.GetDriveNamesAsync();

            CategoriesList.ItemsSource =
                new[] { new CategoryFilterOption(null, "All") }
                    .Concat(categories.Select(c =>
                        new CategoryFilterOption(c.Id, c.Name)))
                    .ToList();

            DrivesList.ItemsSource =
                new[] { new DriveFilterOption(null, "All") }
                    .Concat(drives.Select(d =>
                        new DriveFilterOption(d, d)))
                    .ToList();

            CategoriesList.SelectedIndex = 0;
            DrivesList.SelectedIndex = 0;
        }
        finally
        {
            _updatingFilters = false;
        }
    }
    
    private async Task LoadPageAsync(int page)
    {
        if (_isLoading)
            return;

        var totalPages = (int)Math.Ceiling((double)_totalResults / PageSize);

        page = Math.Clamp(page, 1, Math.Max(1, totalPages));

        _isLoading = true;

        try
        {
            var category = CategoriesList.SelectedItem as CategoryFilterOption;
            var drive = DrivesList.SelectedItem as DriveFilterOption;

            _currentPage = page;
            _currentOffset = (page - 1) * PageSize;

            var files = await Database.SearchFilesAsync(
                SearchBox.Text,
                category?.Id,
                drive?.Name,
                PageSize,
                _currentOffset);

            FilesList.ItemsSource = files;
            EmptyStateText.Visibility = files.Count == 0
                ? Visibility.Visible
                : Visibility.Collapsed;

            UpdatePagination();
        }
        finally
        {
            _isLoading = false;
        }
    }

    private async void OnCategorySelectionChanged(
        object sender,
        SelectionChangedEventArgs e)
    {
        if (_updatingFilters)
            return;

        var category = CategoriesList.SelectedItem as CategoryFilterOption;

        _updatingFilters = true;

        try
        {
            var drives = await Database.GetDriveNamesAsync(category?.Id);

            var options = new[]
                {
                    new DriveFilterOption(null, "All")
                }
                .Concat(drives.Select(d => new DriveFilterOption(d, d)))
                .ToList();

            var currentDrive = (DrivesList.SelectedItem as DriveFilterOption)?.Name;

            DrivesList.ItemsSource = options;

            var matchingIndex = options.FindIndex(d => d.Name == currentDrive);
            DrivesList.SelectedIndex = matchingIndex >= 0 ? matchingIndex : 0;
        }
        finally
        {
            _updatingFilters = false;
        }

        await SearchFilesAsync();
    }

    private async void OnDriveSelectionChanged(
        object sender,
        SelectionChangedEventArgs e)
    {
        if (_updatingFilters)
            return;

        var drive = DrivesList.SelectedItem as DriveFilterOption;

        _updatingFilters = true;

        try
        {
            var categories = drive?.Name is null
                ? await Database.GetCategoriesAsync()
                : await Database.GetCategoriesForDriveAsync(drive.Name);

            var options = new[]
                {
                    new CategoryFilterOption(null, "All")
                }
                .Concat(categories.Select(c =>
                    new CategoryFilterOption(c.Id, c.Name)))
                .ToList();

            var currentCategory = (CategoriesList.SelectedItem as CategoryFilterOption)?.Id;

            CategoriesList.ItemsSource = options;

            var matchingIndex = options.FindIndex(c => c.Id == currentCategory);
            CategoriesList.SelectedIndex = matchingIndex >= 0 ? matchingIndex : 0;
        }
        finally
        {
            _updatingFilters = false;
        }

        await SearchFilesAsync();
    }
    
    private async void OnFirstPageClick(object sender, RoutedEventArgs e)
    {
        await LoadPageAsync(1);
    }

    private async void OnGoToPageBoxKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key != Windows.System.VirtualKey.Enter)
            return;

        e.Handled = true;

        if (double.IsNaN(GoToPageBox.Value))
            return;

        await LoadPageAsync((int)GoToPageBox.Value);
    }
    
    private async void OnGoToPageClick(object sender, RoutedEventArgs e)
    {
        if (double.IsNaN(GoToPageBox.Value))
            return;

        var page = (int)GoToPageBox.Value;

        await LoadPageAsync(page);
    }

    private async void OnLastPageClick(object sender, RoutedEventArgs e)
    {
        var totalPages = (int)Math.Ceiling((double)_totalResults / PageSize);
        await LoadPageAsync(totalPages);
    }

    private async void OnNextPageClick(object sender, RoutedEventArgs e)
    {
        await LoadPageAsync(_currentPage + 1);
    }

    private async void OnPreviousPageClick(object sender, RoutedEventArgs e)
    {
        await LoadPageAsync(_currentPage - 1);
    }

    private async void OnSearchQuerySubmitted(
        AutoSuggestBox sender,
        AutoSuggestBoxQuerySubmittedEventArgs args)
    {
        await SearchFilesAsync();
    }

    private async void OnSearchTextChanged(
        AutoSuggestBox sender,
        AutoSuggestBoxTextChangedEventArgs args)
    {
        if (args.Reason != AutoSuggestionBoxTextChangeReason.UserInput)
            return;

        if (string.IsNullOrWhiteSpace(sender.Text))
            await SearchFilesAsync();
    }

    private async Task SearchFilesAsync()
    {
        if (_isLoading)
            return;

        _isLoading = true;

        try
        {
            _currentPage = 1;
            _currentOffset = 0;

            var category = CategoriesList.SelectedItem as CategoryFilterOption;
            var drive = DrivesList.SelectedItem as DriveFilterOption;

            _totalResults = await Database.CountSearchFilesAsync(
                SearchBox.Text,
                category?.Id,
                drive?.Name);

            var files = await Database.SearchFilesAsync(
                SearchBox.Text,
                category?.Id,
                drive?.Name,
                PageSize,
                _currentOffset);

            FilesList.ItemsSource = files;
            
            EmptyStateText.Text = files.Count == 0
                ? "No files found."
                : "";

            EmptyStateText.Visibility = files.Count == 0
                ? Visibility.Visible
                : Visibility.Collapsed;

            _currentOffset = files.Count;

            UpdatePagination();
        }
        finally
        {
            _isLoading = false;
        }
    }

    private void UpdatePagination()
    {
        var totalPages = (int)Math.Ceiling((double)_totalResults / PageSize);

        ResultCountText.Text = $"{_totalResults:N0} results";
        var firstResult = _totalResults == 0 ? 0 : _currentOffset + 1;
        var lastResult = Math.Min(_currentOffset + PageSize, _totalResults);

        PageInfoText.Text =
            $"Page {_currentPage} of {totalPages} ({firstResult:N0}–{lastResult:N0})";

        FirstPageButton.IsEnabled = _currentPage > 1;
        PreviousPageButton.IsEnabled = _currentPage > 1;

        NextPageButton.IsEnabled = _currentPage < totalPages;
        LastPageButton.IsEnabled = _currentPage < totalPages;
        
        GoToPageBox.Maximum = Math.Max(1, totalPages);
        GoToPageBox.Value = _currentPage;
    }
}