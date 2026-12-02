using Microsoft.Maui;

namespace $safeprojectname$;

public partial class MainPage : ContentPage
{
    public MainPage()
    {
        InitializeComponent();

        // Prevents content from overlapping the status bar on iOS
        SafeAreaEdges = SafeAreaEdges.All;
    }
}
