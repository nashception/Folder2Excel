using Folder2Excel.Data;
using Folder2Excel.Models;
using Microsoft.UI.Xaml.Input;

namespace Folder2Excel.Views;

public sealed partial class ReadPage : Page
{
    private InventoryDatabase Database =>
        ((App)Application.Current).Database;

    private IReadOnlyList<FileCategory> _categories = [];

    private const int PageSize = 100;
    private int _currentOffset;
    private bool _isLoading;
    private long _totalResults;
    private int _currentPage = 1;

    public ReadPage()
    {
        InitializeComponent();
        Loaded += async (_, _) => await LoadCategoriesAsync();
    }

    private async Task LoadCategoriesAsync()
    {
        _categories = await Database.GetCategoriesAsync();
        CategoriesList.ItemsSource = _categories;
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
            var category = CategoriesList.SelectedItem as FileCategory;
            var drive = DrivesList.SelectedItem as CategoryDrive;

            _currentPage = page;
            _currentOffset = (page - 1) * PageSize;

            var files = await Database.SearchFilesAsync(
                SearchBox.Text,
                category?.Id,
                drive?.Id,
                PageSize,
                _currentOffset);

            FilesList.ItemsSource = files;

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
        if (CategoriesList.SelectedItem is not FileCategory category)
            return;

        var drives = await Database.GetCategoryDrivesAsync(category.Id);
        DrivesList.ItemsSource = drives;

        DrivesList.SelectedItem = null;

        await SearchFilesAsync();
    }

    private async void OnDriveSelectionChanged(
        object sender,
        SelectionChangedEventArgs e)
    {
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

            var category = CategoriesList.SelectedItem as FileCategory;
            var drive = DrivesList.SelectedItem as CategoryDrive;

            _totalResults = await Database.CountSearchFilesAsync(
                SearchBox.Text,
                category?.Id,
                drive?.Id);

            var files = await Database.SearchFilesAsync(
                SearchBox.Text,
                category?.Id,
                drive?.Id,
                PageSize,
                _currentOffset);

            FilesList.ItemsSource = files;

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