namespace PawApp.Views;

/// <summary>
/// A step in the guided walkthrough.
/// </summary>
public class OnboardingStep
{
    public required string Title { get; init; }
    public required string Body { get; init; }

    /// <summary>The visual element to highlight on the page.</summary>
    public required View Target { get; init; }
}

/// <summary>
/// Full-screen guided tooltip walkthrough overlay.
/// Works by computing the absolute screen position of each target element
/// and repositioning a highlight border + tooltip card accordingly.
/// </summary>
public partial class OnboardingOverlay : ContentView
{
    // ── Events ──────────────────────────────────────────────────────────────
    /// <summary>Raised when the walkthrough is fully finished (last step → Next clicked).</summary>
    public event EventHandler? WalkthroughFinished;

    /// <summary>Raised when the user clicks Skip at any step.</summary>
    public event EventHandler? WalkthroughSkipped;

    // ── State ────────────────────────────────────────────────────────────────
    private List<OnboardingStep> _steps = new();
    private int _currentIndex = 0;

    // Tooltip card preferred dimensions (used for positioning logic)
    private const double TooltipWidth  = 280;
    private const double TooltipHeight = 160;
    private const double TooltipMargin = 12;

    public OnboardingOverlay()
    {
        InitializeComponent();
    }

    // ── Public API ───────────────────────────────────────────────────────────

    /// <summary>
    /// Supply the list of steps and start the walkthrough from step 0.
    /// Call this after the overlay has been attached to the visual tree.
    /// </summary>
    public async Task StartAsync(List<OnboardingStep> steps)
    {
        _steps = steps;
        _currentIndex = 0;
        // Small delay so the dashboard page fully lays out before we dim it.
        // Without this the background appears blank on first show on Android.
        await Task.Delay(120);
        await ShowStepAsync(_currentIndex);
    }

    // ── Private helpers ──────────────────────────────────────────────────────

    private async Task ShowStepAsync(int index)
    {
        if (index < 0 || index >= _steps.Count) return;

        var step = _steps[index];

        // Update text
        StepIndicatorLabel.Text  = $"Step {index + 1} of {_steps.Count}";
        TooltipTitleLabel.Text   = step.Title;
        TooltipBodyLabel.Text    = step.Body;
        NextButton.Text          = (index == _steps.Count - 1) ? "Finish" : "Next";

        // Compute position of the target element relative to the overlay root
        var bounds = await GetElementBoundsAsync(step.Target);

        // Calculate hole padding (makes the bright area slightly larger than the raw target bounds)
        double padding = 8;
        Rect hole = new Rect(bounds.X - padding, bounds.Y - padding, bounds.Width + (padding * 2), bounds.Height + (padding * 2));

        // Get total screen dimensions
        double pageWidth  = RootLayout.Width > 0 ? RootLayout.Width : 400;
        double pageHeight = RootLayout.Height > 0 ? RootLayout.Height : 800;

        // Position the 4 dim layers around the hole
        AbsoluteLayout.SetLayoutBounds(DimTop, new Rect(0, 0, pageWidth, hole.Y));
        AbsoluteLayout.SetLayoutBounds(DimBottom, new Rect(0, hole.Bottom, pageWidth, pageHeight - hole.Bottom));
        AbsoluteLayout.SetLayoutBounds(DimLeft, new Rect(0, hole.Y, hole.X, hole.Height));
        AbsoluteLayout.SetLayoutBounds(DimRight, new Rect(hole.Right, hole.Y, pageWidth - hole.Right, hole.Height));

        // Position the highlight orange border exactly over the hole
        HighlightBox.IsVisible = true;
        AbsoluteLayout.SetLayoutBounds(HighlightBox,
            new Rect(hole.X + 4, hole.Y + 4, hole.Width - 8, hole.Height - 8)); // snug fit inside the hole

        // Choose tooltip Y: prefer below the target, fall back to above if near bottom
        double tooltipY;
        if (bounds.Bottom + TooltipHeight + TooltipMargin < pageHeight)
            tooltipY = bounds.Bottom + TooltipMargin;
        else
            tooltipY = bounds.Y - TooltipHeight - TooltipMargin;

        // Clamp tooltip X so it doesn't clip off-screen
        double tooltipX   = Math.Max(8, Math.Min(bounds.X, pageWidth - TooltipWidth - 8));

        TooltipCard.IsVisible = true;
        AbsoluteLayout.SetLayoutBounds(TooltipCard,
            new Rect(tooltipX, tooltipY, TooltipWidth, TooltipHeight));

        // Subtle fade-in animation for the tooltip
        TooltipCard.Opacity = 0;
        await TooltipCard.FadeTo(1, 220);
    }

    /// <summary>
    /// Calculates the bounding rectangle of <paramref name="element"/>
    /// in the coordinate space of this overlay's root AbsoluteLayout.
    ///
    /// Strategy: We use element.GetLocationOnScreen() (available in MAUI) and map it
    /// through the Page's window position.  As a safe fallback we walk the visual tree.
    /// </summary>
    private async Task<Rect> GetElementBoundsAsync(View element)
    {
        // Wait robustly for the Android layout engine to fully measure the UI element
        // Otherwise Width/Height will be -1 and the dim layer will cover the target!
        int waitAttempts = 0;
        while ((element.Width <= 0 || element.Height <= 0 || RootLayout.Width <= 0) && waitAttempts < 20)
        {
            await Task.Delay(50);
            waitAttempts++;
        }

        try
        {
            double x = 0, y = 0;
            View? current = element;

            while (current != null)
            {
                x += current.X;
                y += current.Y;

                // Stop when we reach the ScrollContentLayout (the inner Grid of the ScrollView)
                // because the overlay is injected exactly there!
                if (current.Parent == null || current.Parent is ScrollView)
                    break;

                current = current.Parent as View;
            }

            return new Rect(x, y, element.Width, element.Height);
        }
        catch
        {
            // Fallback: center of screen so the UI is never broken
            double cx = (RootLayout.Width  - element.Width)  / 2;
            double cy = (RootLayout.Height - element.Height) / 2;
            return new Rect(cx, cy, element.Width, element.Height);
        }
    }

    // ── Button handlers ───────────────────────────────────────────────────────

    private async void OnNextClicked(object? sender, EventArgs e)
    {
        if (_currentIndex == _steps.Count - 1)
        {
            // Last step — signal finished
            WalkthroughFinished?.Invoke(this, EventArgs.Empty);
        }
        else
        {
            _currentIndex++;
            await ShowStepAsync(_currentIndex);
        }
    }

    private void OnSkipClicked(object? sender, EventArgs e)
    {
        WalkthroughSkipped?.Invoke(this, EventArgs.Empty);
    }
}
