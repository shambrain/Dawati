using System.Windows;

namespace WpfUiSpike;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        DataContext = new[]
        {
            new { Name = "السيد أحمد الراشد", Family = "الراشد" },
            new { Name = "Ahmad Al-Rashid", Family = "Al-Rashid" },
            new { Name = "مريم بنت علي", Family = "بن علي" }
        };
    }

    private void ToggleDirection_Click(object sender, RoutedEventArgs e)
    {
        FlowDirection = FlowDirection == FlowDirection.LeftToRight
            ? FlowDirection.RightToLeft
            : FlowDirection.LeftToRight;
    }
}
