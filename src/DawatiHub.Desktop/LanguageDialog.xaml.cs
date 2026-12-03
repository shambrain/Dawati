using System.Windows;

namespace DawatiHub.Desktop;

public partial class LanguageDialog : Window
{
    public LanguageDialog()
    {
        InitializeComponent();
    }

    public string SelectedLanguage { get; private set; } = "ar";

    private void Arabic_Click(object sender, RoutedEventArgs e)
    {
        SelectedLanguage = "ar";
        DialogResult = true;
    }

    private void English_Click(object sender, RoutedEventArgs e)
    {
        SelectedLanguage = "en";
        DialogResult = true;
    }
}
