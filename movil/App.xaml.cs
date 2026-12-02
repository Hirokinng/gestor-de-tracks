namespace Gestor_de_tracks_movil
{
    public partial class App : Application
    {
        public App()
        {
            InitializeComponent();
            UserAppTheme = AppTheme.Dark;

            MainPage = new AppShell();
        }
    }
}
