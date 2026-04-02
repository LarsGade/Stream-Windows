namespace IPTVPlayer.Android;

public partial class App : Application
{
    public App()
    {
        InitializeComponent();
        MainPage = new NavigationPage(new MainPage())
        {
            BarBackgroundColor = Color.FromArgb("#121620"),
            BarTextColor = Colors.White
        };
    }
}
