using Fantasy.Mobile.Core.Models;

namespace Fantasy.Mobile.Controls;

/// <summary>Los dos equipos con un marcador en medio.</summary>
public partial class MatchScoreView : ContentView
{
    public static readonly BindableProperty MatchProperty = BindableProperty.Create(nameof(Match), typeof(Match), typeof(MatchScoreView));

    public static readonly BindableProperty ScoreProperty = BindableProperty.Create(nameof(Score), typeof(string), typeof(MatchScoreView));

    public MatchScoreView()
    {
        InitializeComponent();
    }

    public Match? Match
    {
        get => (Match?)GetValue(MatchProperty);
        set => SetValue(MatchProperty, value);
    }

    public string? Score
    {
        get => (string?)GetValue(ScoreProperty);
        set => SetValue(ScoreProperty, value);
    }
}
