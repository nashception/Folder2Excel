using Folder2Excel.Data;
using Folder2Excel.Models;

namespace Folder2Excel.Views;

public sealed partial class ReadPage : Page
{
    private InventoryDatabase Database =>
        ((App)Application.Current).Database;

    private IReadOnlyList<FileCategory> _categories = [];

    private const int PageSize = 100;
    private int _currentOffset;
    private bool _hasMoreResults;
    private bool _isLoading;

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

    private async Task LoadNextPageAsync()
    {
        if (_isLoading || !_hasMoreResults)
            return;

        _isLoading = true;

        try
        {
            var category = CategoriesList.SelectedItem as FileCategory;
            var drive = DrivesList.SelectedItem as CategoryDrive;

            var files = await Database.SearchFilesAsync(
                SearchBox.Text,
                category?.Id,
                drive?.Id,
                PageSize,
                _currentOffset);

            var currentFiles = FilesList.ItemsSource as IEnumerable<InventoryFile>
                               ?? [];

            FilesList.ItemsSource = currentFiles.Concat(files).ToList();

            _currentOffset += files.Count;
            _hasMoreResults = files.Count == PageSize;
            
            LoadMoreButton.Visibility = _hasMoreResults
                ? Visibility.Visible
                : Visibility.Collapsed;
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
    
    private async void OnLoadMoreClick(
        object sender,
        RoutedEventArgs e)
    {
        await LoadNextPageAsync();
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

        _currentOffset = 0;
        _hasMoreResults = false;
        _isLoading = true;

        try
        {
            var category = CategoriesList.SelectedItem as FileCategory;
            var drive = DrivesList.SelectedItem as CategoryDrive;

            var files = await Database.SearchFilesAsync(
                SearchBox.Text,
                category?.Id,
                drive?.Id,
                PageSize,
                _currentOffset);

            FilesList.ItemsSource = files;
            _currentOffset += files.Count;
            _hasMoreResults = files.Count == PageSize;
            
            LoadMoreButton.Visibility = _hasMoreResults
                ? Visibility.Visible
                : Visibility.Collapsed;
        }
        finally
        {
            _isLoading = false;
        }
    }
}