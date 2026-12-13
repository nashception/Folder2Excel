namespace Folder2Excel.Views;

public sealed partial class ShellPage : Page
{
    public ShellPage()
    {
        InitializeComponent();

        AppNavigation.SelectedItem = AppNavigation.MenuItems[0];
        ContentFrame.Navigate(typeof(ScanPage));
    }

    private void OnNavigationSelectionChanged(
        NavigationView sender,
        NavigationViewSelectionChangedEventArgs args)
    {
        if (args.SelectedItem is not NavigationViewItem item)
            return;

        switch (item.Tag)
        {
            case "Scan":
                ContentFrame.Navigate(typeof(ScanPage));
                break;

            case "Browse":
                ContentFrame.Navigate(typeof(ReadPage));
                break;
        }
    }
}