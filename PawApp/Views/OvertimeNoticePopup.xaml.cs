namespace PawApp.Views;

public partial class OvertimeNoticePopup : ContentView
{
    public event EventHandler? Acknowledged;

    public OvertimeNoticePopup()
    {
        InitializeComponent();
    }

    private void OnGotItClicked(object? sender, EventArgs e)
    {
        Acknowledged?.Invoke(this, EventArgs.Empty);
    }
}
