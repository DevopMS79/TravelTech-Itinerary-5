using System.Windows;

namespace TravelTech.UI.Views;

public partial class RecipientEmailWindow : Window
{
    public string RecipientEmail { get; private set; } = "";

    public RecipientEmailWindow()
    {
        InitializeComponent();

        Loaded += (s, e) => EmailTextBox.Focus();
    }

    private void ContinueButton_Click(object sender, RoutedEventArgs e)
    {
        var email = EmailTextBox.Text.Trim();

        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@'))
        {
            MessageBox.Show(
                "Please enter a valid email address.",
                "TravelTech",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return;
        }

        RecipientEmail = email;
        DialogResult = true;
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }
}