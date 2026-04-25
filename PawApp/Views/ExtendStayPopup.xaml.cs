namespace PawApp.Views;

public partial class ExtendStayPopup : ContentView
{
    // Raised when the user submits a valid extension request.
    // args: (additionalHours, reason)
    public event EventHandler<(int Hours, string? Reason)>? Submitted;

    // Raised when the user cancels.
    public event EventHandler? Cancelled;

    public ExtendStayPopup()
    {
        InitializeComponent();
    }

    /// <summary>
    /// Updates the subtitle to include the pet's name so the popup feels personalised.
    /// Call this after creating the popup and before adding it to the page.
    /// </summary>
    public void SetPetName(string petName)
    {
        SubtitleLabel.Text = $"Request additional time for {petName}";
    }

    private void OnSubmitClicked(object? sender, EventArgs e)
    {
        // Validate hours
        var raw = HoursEntry.Text?.Trim();
        if (string.IsNullOrWhiteSpace(raw) || !int.TryParse(raw, out var hours) || hours <= 0)
        {
            ErrorLabel.Text = "Please enter a valid number of hours (1 or more).";
            ErrorLabel.IsVisible = true;
            return;
        }

        ErrorLabel.IsVisible = false;

        var reason = ReasonEditor.Text?.Trim();
        if (string.IsNullOrWhiteSpace(reason))
            reason = null;

        Submitted?.Invoke(this, (hours, reason));
    }

    private void OnCancelClicked(object? sender, EventArgs e)
    {
        Cancelled?.Invoke(this, EventArgs.Empty);
    }
}
