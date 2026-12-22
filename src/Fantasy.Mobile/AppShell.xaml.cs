namespace Fantasy.Mobile;

public partial class AppShell : Shell
{
    public AppShell(bool isAdmin)
    {
        InitializeComponent();

        // Solo es comodidad: el API rechaza el cierre a quien no sea administrador.
        if (!isAdmin)
        {
            Tabs.Items.Remove(MatchesTab);
        }
    }
}
