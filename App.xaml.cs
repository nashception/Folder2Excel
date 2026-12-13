using System.Diagnostics;
using Folder2Excel.Data;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Navigation;

namespace Folder2Excel
{
    /// <summary>
    /// Provides application-specific behavior to supplement the default Application class.
    /// </summary>
    public partial class App : Application
    {
        private Window window = Window.Current;
        public Window MainWindow => window;

        public InventoryDatabase Database { get; } =
            new(Path.Combine(AppContext.BaseDirectory, "app.db"));

        public bool DatabaseInitialized { get; private set; }

        /// <summary>
        /// Initializes the singleton application object.  This is the first line of authored code
        /// executed, and as such is the logical equivalent of main() or WinMain().
        /// </summary>
        public App()
        {
            this.InitializeComponent();
        }

        private async Task InitializeDatabaseAsync()
        {
            await Database.InitializeAsync();
            DatabaseInitialized = true;
        }

        /// <summary>
        /// Invoked when the application is launched normally by the end user.  Other entry points
        /// will be used such as when the application is launched to open a specific file.
        /// </summary>
        /// <param name="e">Details about the launch request and process.</param>
        protected override async void OnLaunched(LaunchActivatedEventArgs e)
        {
            try
            {
                await InitializeDatabaseAsync();
            }
            catch (Exception ex)
            {
                Debug.WriteLine(ex);
                throw;
            }

            window ??= new Window();
            window.ExtendsContentIntoTitleBar = false;
            window.SystemBackdrop = new MicaBackdrop();
            window.AppWindow.TitleBar.PreferredTheme = TitleBarTheme.UseDefaultAppMode;

            if (window.AppWindow.Presenter is OverlappedPresenter presenter)
            {
                //presenter.SetBorderAndTitleBar(false, false);
                presenter.Maximize();
            }

            if (window.Content is not Frame rootFrame)
            {
                rootFrame = new Frame();
                rootFrame.NavigationFailed += OnNavigationFailed;
                window.Content = rootFrame;
            }

            _ = rootFrame.Navigate(typeof(ShellPage), e.Arguments);
            window.Activate();
        }

        /// <summary>
        /// Invoked when Navigation to a certain page fails
        /// </summary>
        /// <param name="sender">The Frame which failed navigation</param>
        /// <param name="e">Details about the navigation failure</param>
        void OnNavigationFailed(object sender, NavigationFailedEventArgs e)
        {
            throw new Exception("Failed to load Page " + e.SourcePageType.FullName);
        }
    }
}