using PawApp.Shared.Models;
using Microsoft.Maui.Controls;

namespace PawApp.Views;

public partial class ReceiptPopup : ContentView
{
    public event EventHandler? Closed;

    public ReceiptPopup()
    {
        InitializeComponent();
    }

    public void PopulateReceipt(Booking baseStay, List<Booking> extensions, string ownerName, string ownerEmail)
    {
        DateLabel.Text = (baseStay.ActualStartTime ?? baseStay.StartDate).ToString("yyyy-MM-dd HH:mm");
        PetNameLabel.Text = baseStay.PetName?.ToUpper() ?? "UNKNOWN PET";
        OwnerNameLabel.Text = ownerName?.ToUpper() ?? "UNKNOWN OWNER";
        OwnerEmailLabel.Text = ownerEmail ?? "-";

        ItemsContainer.Children.Clear();
        decimal totalBill = 0;

        // 1. Add Base Stay
        AddReceiptItem("BASE BOARDING", baseStay.Hours, baseStay.TotalCost);
        totalBill += baseStay.TotalCost;

        // 2. Add Extensions
        if (extensions != null && extensions.Any())
        {
            // Combine all extensions into one clean line, OR list them out. 
            // The user said: "extend/overtime: 2 hr  price:100" so we can group them up.
            int totalExtensionHours = extensions.Sum(e => e.Hours);
            decimal totalExtensionCost = extensions.Sum(e => e.TotalCost);

            AddReceiptItem("EXTEND / OVERTIME", totalExtensionHours, totalExtensionCost);
            totalBill += totalExtensionCost;
        }

        // 3. Set Total Amount at the top
        TopTotalLabel.Text = $"₱{totalBill:F2}";
        BottomTotalLabel.Text = $"₱{totalBill:F2}";
    }

    private void AddReceiptItem(string title, int hours, decimal price)
    {
        var grid = new Grid
        {
            ColumnDefinitions = 
            {
                new ColumnDefinition { Width = GridLength.Star },
                new ColumnDefinition { Width = GridLength.Auto }
            }
        };

        // Item Name & Hours
        var leftStack = new VerticalStackLayout { Spacing = 2 };
        leftStack.Children.Add(new Label 
        { 
            Text = title, 
            FontAttributes = FontAttributes.Bold, 
            FontSize = 14,
            TextColor = Color.FromArgb("#1A1A1A") 
        });
        leftStack.Children.Add(new Label 
        { 
            Text = $"{hours} hr(s) @ ₱{(price / (hours > 0 ? hours : 1)):F2}/hr", 
            FontSize = 12, 
            TextColor = Color.FromArgb("#6B7280") 
        });

        grid.Add(leftStack, 0);

        // Price
        grid.Add(new Label 
        { 
            Text = $"₱{price:F2}", 
            FontAttributes = FontAttributes.Bold,
            FontSize = 14,
            TextColor = Color.FromArgb("#1A1A1A"), 
            VerticalOptions = LayoutOptions.Center,
            HorizontalOptions = LayoutOptions.End
        }, 1);

        ItemsContainer.Children.Add(grid);
    }

    private async void OnEmailClicked(object? sender, EventArgs e)
    {
        if (Screenshot.Default.IsCaptureSupported)
        {
            try
            {
                // Capture the receipt element
                var screenshot = await Screenshot.Default.CaptureAsync();
                var file = Path.Combine(FileSystem.CacheDirectory, $"pawapp_receipt_{DateLabel.Text.Replace(":", "").Replace(" ", "_")}.png");
                
                using (Stream stream = await screenshot.OpenReadAsync())
                using (FileStream fileStream = File.OpenWrite(file))
                {
                    await stream.CopyToAsync(fileStream);
                }

                // Launch explicit Email Composer
                var emailAddress = OwnerEmailLabel.Text != "-" && OwnerEmailLabel.Text != "Unknown Email" ? OwnerEmailLabel.Text : "";
                
                var message = new EmailMessage
                {
                    Subject = $"PawApp Boarding Receipt - {PetNameLabel.Text}",
                    Body = $"Hi {OwnerNameLabel.Text},\n\nThank you for choosing PawApp!\n\nAttached is the receipt for {PetNameLabel.Text}'s recent boarding stay.\n\nTotal Paid: {BottomTotalLabel.Text}\n\nWarm regards,\nThe PawApp Team",
                    To = string.IsNullOrWhiteSpace(emailAddress) ? new List<string>() : new List<string> { emailAddress }
                };

                message.Attachments.Add(new EmailAttachment(file));

                await Email.Default.ComposeAsync(message);
            }
            catch (FeatureNotSupportedException)
            {
                System.Diagnostics.Debug.WriteLine($"Email not supported on this device.");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Email failed: {ex.Message}");
            }
        }
    }

    private void OnCloseClicked(object? sender, EventArgs e)
    {
        Closed?.Invoke(this, EventArgs.Empty);
    }
}
