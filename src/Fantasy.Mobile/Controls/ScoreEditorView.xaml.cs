using Fantasy.Mobile.Core.Models;

namespace Fantasy.Mobile.Controls;

/// <summary>Los dos equipos con una casilla de goles cada uno.</summary>
public partial class ScoreEditorView : ContentView
{
    public static readonly BindableProperty MatchProperty = BindableProperty.Create(nameof(Match), typeof(Match), typeof(ScoreEditorView));

    public static readonly BindableProperty GoalsLocalProperty =
        BindableProperty.Create(nameof(GoalsLocal), typeof(string), typeof(ScoreEditorView), defaultBindingMode: BindingMode.TwoWay);

    public static readonly BindableProperty GoalsVisitorProperty =
        BindableProperty.Create(nameof(GoalsVisitor), typeof(string), typeof(ScoreEditorView), defaultBindingMode: BindingMode.TwoWay);

    public static readonly BindableProperty CanEditProperty = BindableProperty.Create(nameof(CanEdit), typeof(bool), typeof(ScoreEditorView));

    public ScoreEditorView()
    {
        InitializeComponent();
    }

    public Match? Match
    {
        get => (Match?)GetValue(MatchProperty);
        set => SetValue(MatchProperty, value);
    }

    public string? GoalsLocal
    {
        get => (string?)GetValue(GoalsLocalProperty);
        set => SetValue(GoalsLocalProperty, value);
    }

    public string? GoalsVisitor
    {
        get => (string?)GetValue(GoalsVisitorProperty);
        set => SetValue(GoalsVisitorProperty, value);
    }

    public bool CanEdit
    {
        get => (bool)GetValue(CanEditProperty);
        set => SetValue(CanEditProperty, value);
    }
}
