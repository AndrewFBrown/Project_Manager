using Project_Manager.Desktop.Models;
using Project_Manager.Desktop.Services;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Project_Manager.Desktop
{
    public partial class MainWindow
    {
        private void DashboardButton_Click(object sender, RoutedEventArgs e)
        {
            ShowPage(DashboardPage, DashboardButton,
                "Dashboard",
                "Project overview and recent activity.");
        }

        private void ImportReportsButton_Click(object sender, RoutedEventArgs e)
        {
            ShowPage(ImportPage, ImportReportsButton,
                "Import Daily Reports",
                "Import new worksheets from the cumulative project workbook.");
        }

        private void DailyReportsButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            LoadDailyReports();

            ShowPage(
                DailyReportsPage,
                DailyReportsButton,
                "Daily Reports",
                "Browse and inspect imported project reports.");
        }

        private void LoadDailyReports()
        {
            var reports =
                _dailyReportRepository.GetReportSummaries(
                    DatabaseService.DefaultProjectId);

            DailyReportsDataGrid.ItemsSource = reports;
        }

        private void GenerateReportsButton_Click(object sender, RoutedEventArgs e)
        {
            ShowPage(GenerateReportsPage, GenerateReportsButton,
                "Generate Reports",
                "Create weekly, monthly, and comparison reports.");
        }

        private void RatesBudgetButton_Click(
    object sender,
    RoutedEventArgs e)
        {
            LoadWorkItemRates();
            LoadFuelPricePeriods();
            LoadEquipmentFuelTypes();

            ShowPage(
                RatesBudgetPage,
                RatesBudgetButton,
                "Rates & Budget",
                "Manage work rates, fuel prices, and equipment fuel types.");
        }

        private void AskProjectDataButton_Click(object sender, RoutedEventArgs e)
        {
            ShowPage(AskProjectDataPage, AskProjectDataButton,
                "Ask Project Data",
                "Ask natural-language questions about project history.");
        }

        private void SettingsButton_Click(object sender, RoutedEventArgs e)
        {
            ShowPage(SettingsPage, SettingsButton,
                "Settings",
                "Configure database and application options.");
        }

        private void ShowPage(
            UIElement selectedPage,
            Button selectedButton,
            string title,
            string subtitle)
        {
            DashboardPage.Visibility = Visibility.Collapsed;
            ImportPage.Visibility = Visibility.Collapsed;
            DailyReportsPage.Visibility = Visibility.Collapsed;
            GenerateReportsPage.Visibility = Visibility.Collapsed;
            RatesBudgetPage.Visibility = Visibility.Collapsed;
            AskProjectDataPage.Visibility = Visibility.Collapsed;
            SettingsPage.Visibility = Visibility.Collapsed;

            selectedPage.Visibility = Visibility.Visible;
            PageTitleTextBlock.Text = title;
            PageSubtitleTextBlock.Text = subtitle;

            ResetNavigationButtons();
            selectedButton.Background = CreateBrush("#273D67");
            selectedButton.Foreground = Brushes.White;
        }

        private void ResetNavigationButtons()
        {
            Button[] buttons =
            {
                DashboardButton,
                ImportReportsButton,
                DailyReportsButton,
                GenerateReportsButton,
                RatesBudgetButton,
                AskProjectDataButton,
                SettingsButton
            };

            foreach (Button button in buttons)
            {
                button.Background = Brushes.Transparent;
                button.Foreground = CreateBrush("#D8DFED");
            }
        }

        private static Brush CreateBrush(string hexColor)
        {
            return (Brush)new BrushConverter()
                .ConvertFromString(hexColor)!;
        }

        private void DailyReportsDataGrid_SelectionChanged(
    object sender,
    SelectionChangedEventArgs e)
        {
            if (DailyReportsDataGrid.SelectedItem
                is not DailyReportSummary selectedReport)
            {
                return;
            }

            ProgressDataGrid.ItemsSource =
                _dailyReportRepository.GetProgressRecords(
                    selectedReport.Id);

            EquipmentDataGrid.ItemsSource =
                _dailyReportRepository.GetEquipmentRecords(
                    selectedReport.Id);

            PersonnelDataGrid.ItemsSource =
                _dailyReportRepository.GetPersonnelRecords(
                    selectedReport.Id);

            ActivitiesDataGrid.ItemsSource =
                _dailyReportRepository.GetActivityRecords(
                    selectedReport.Id);
        }

        private void RefreshDailyReportsButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            LoadDailyReports();
        }

    }
}
