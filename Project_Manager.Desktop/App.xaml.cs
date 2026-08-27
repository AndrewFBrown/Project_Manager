using System.Configuration;
using System.Data;
using System.Windows;
using QuestPDF.Infrastructure;

namespace Project_Manager.Desktop
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        protected override void OnStartup(
    StartupEventArgs e)
        {
            base.OnStartup(e);

            // Suitable while developing and evaluating.
            QuestPDF.Settings.License =
                LicenseType.Evaluation;
        }
    }

}
