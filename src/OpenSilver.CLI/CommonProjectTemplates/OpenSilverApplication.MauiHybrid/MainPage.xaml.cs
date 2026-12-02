using Microsoft.Maui;

namespace OpenSilverApplication.MauiHybrid;

public partial class MainPage : ContentPage
{
    public MainPage()
    {
        InitializeComponent();

        // Prevents content from overlapping the status bar on iOS
        SafeAreaEdges = SafeAreaEdges.All;
    }
}
