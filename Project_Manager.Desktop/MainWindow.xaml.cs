using Microsoft.Win32;
using Project_Manager.Desktop.Models;
using Project_Manager.Desktop.Repositories;
using Project_Manager.Desktop.Services;
using System;
using System.Windows;

namespace Project_Manager.Desktop
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private readonly DatabaseService _databaseService;
        private readonly ImportedSheetRepository _importedSheetRepository;
        private readonly DailyReportParser _dailyReportParser;
        private readonly DailyReportRepository _dailyReportRepository;
        private readonly WorkbookImportService _workbookImportService;
        private readonly WorkItemRepository _workItemRepository;
        private readonly FuelRepository _fuelRepository;
        private readonly OllamaAiChatService _ollamaAiChatService;
        private readonly ProjectQuestionRouterService _projectQuestionRouterService;
        private readonly ProjectDataToolService _projectDataToolService;
        private readonly ProjectToolCatalog _projectToolCatalog;
        private readonly ProjectAgentService _projectAgentService;

        public MainWindow()
        {
            InitializeComponent();

            _databaseService = new DatabaseService();
            _databaseService.InitializeDatabase();

            _importedSheetRepository =
                new ImportedSheetRepository(_databaseService);

            _dailyReportRepository =
                new DailyReportRepository(_databaseService);

            _dailyReportParser =
                new DailyReportParser();

            _workbookImportService =
                new WorkbookImportService(
                    _dailyReportParser,
                    _importedSheetRepository,
                    _dailyReportRepository
                );
            _workItemRepository =
                new WorkItemRepository(_databaseService);

            _fuelRepository =
                new FuelRepository(_databaseService);

            _ollamaAiChatService =
                new OllamaAiChatService(
                    "http://localhost:11434/",
                    "qwen3:8b");

            _projectQuestionRouterService =
                new ProjectQuestionRouterService(
                    "http://localhost:11434/",
                    "qwen3:8b");

            _projectDataToolService =
                new ProjectDataToolService(
                    _dailyReportRepository,
                    _fuelRepository,
                    _workItemRepository);

            _projectToolCatalog =
                new ProjectToolCatalog(
                    _projectDataToolService);

            _projectAgentService =
                new ProjectAgentService(
                    "http://localhost:11434/",
                    "qwen3:8b",
                    _projectToolCatalog);

            InitializeAiChat();
        }

        private async void SelectExcelButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Title = "Select Daily Report Workbook",
                Filter = "Excel Files (*.xlsx)|*.xlsx",
                CheckFileExists = true,
                Multiselect = false
            };

            if (dialog.ShowDialog() != true)
            {
                return;
            }

            SelectedFileTextBlock.Text =
                System.IO.Path.GetFileName(dialog.FileName);

            SheetListBox.Items.Clear();

            ImportedCountTextBlock.Text = "0";
            SkippedCountTextBlock.Text = "0";
            FailedCountTextBlock.Text = "0";

            StatusTextBlock.Text = "Importing...";
            ImportProgressBar.IsIndeterminate = true;
            ImportButton.IsEnabled = false;

            var progress = new Progress<string>(message =>
            {
                SheetListBox.Items.Add(message);

                if (SheetListBox.Items.Count > 0)
                {
                    SheetListBox.ScrollIntoView(
                        SheetListBox.Items[
                            SheetListBox.Items.Count - 1]);
                }
            });

            try
            {
                WorkbookImportResult result =
                    await _workbookImportService.ImportWorkbookAsync(
                        dialog.FileName,
                        DatabaseService.DefaultProjectId,
                        progress);

                ImportedCountTextBlock.Text =
                    result.ImportedCount.ToString();

                SkippedCountTextBlock.Text =
                    result.SkippedCount.ToString();

                FailedCountTextBlock.Text =
                    result.FailedCount.ToString();

                StatusTextBlock.Text = result.Status;

                SheetListBox.Items.Add("");
                SheetListBox.Items.Add(
                    $"Import status: {result.Status}");
                SheetListBox.Items.Add(
                    $"Imported: {result.ImportedCount}");
                SheetListBox.Items.Add(
                    $"Skipped: {result.SkippedCount}");
                SheetListBox.Items.Add(
                    $"Failed: {result.FailedCount}");

                int reportCount =
                    _dailyReportRepository.GetDailyReportCount(
                        DatabaseService.DefaultProjectId);

                SheetListBox.Items.Add(
                    $"Reports in database: {reportCount}");
            }
            catch (Exception ex)
            {
                StatusTextBlock.Text = "Failed";
                FailedCountTextBlock.Text = "1";

                MessageBox.Show(
                    $"Import failed.\n\n{ex.Message}",
                    "Import Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
            finally
            {
                ImportProgressBar.IsIndeterminate = false;
                ImportProgressBar.Value = 100;
                ImportButton.IsEnabled = true;
            }
        }
    }
}