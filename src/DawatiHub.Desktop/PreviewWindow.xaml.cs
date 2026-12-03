using System.Diagnostics;
using System.IO;
using System.Windows;
using Microsoft.Web.WebView2.Core;

namespace DawatiHub.Desktop;

public partial class PreviewWindow : Window
{
    private readonly string _pdfPath;

    public PreviewWindow(string pdfPath)
    {
        InitializeComponent();
        _pdfPath = pdfPath;
        FlowDirection = LocalizationService.FlowDirection;
        Loaded += OnLoaded;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        try
        {
            var profile = Path.Combine(Path.GetTempPath(), "dawati-webview2");
            Directory.CreateDirectory(profile);
            var environment = await CoreWebView2Environment.CreateAsync(null, profile);
            await Browser.EnsureCoreWebView2Async(environment);
            Browser.CoreWebView2.Navigate(new Uri(_pdfPath).AbsoluteUri);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                this,
                LocalizationService.Get("msg.exportFailed") + Environment.NewLine + ex.Message,
                LocalizationService.Get("app.title"),
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            OpenExternal();
        }
    }

    private void OpenExternal_Click(object sender, RoutedEventArgs e) => OpenExternal();

    private void OpenExternal()
    {
        try
        {
            Process.Start(new ProcessStartInfo(_pdfPath) { UseShellExecute = true });
        }
        catch
        {
            // ignored
        }
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}
