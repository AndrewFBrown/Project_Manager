using Project_Manager.Desktop.Models;
using Project_Manager.Desktop.Services;
using System;
using System.Windows;
using System.Windows.Controls;

namespace Project_Manager.Desktop
{
    public partial class MainWindow
    {
        private void LoadWorkItemRates()
        {
            try
            {
                int createdCount =
                    _workItemRepository.SyncWorkItemsFromProgress(
                        DatabaseService.DefaultProjectId);

                var workItems =
                    _workItemRepository.GetWorkItems(
                        DatabaseService.DefaultProjectId);

                WorkItemRatesDataGrid.ItemsSource =
                    workItems;

                RateStatusTextBlock.Text =
                    createdCount > 0
                        ? $"{createdCount} new work items found. " +
                          $"{workItems.Count} total items loaded."
                        : $"{workItems.Count} work items loaded.";
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Failed to load work-item rates.\n\n{ex.Message}",
                    "Load Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void RefreshRatesButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            LoadWorkItemRates();
        }

        private void SaveAllRatesButton_Click(
    object sender,
    RoutedEventArgs e)
        {
            // Push the value currently being edited into its model.
            WorkItemRatesDataGrid.CommitEdit(
                DataGridEditingUnit.Cell,
                true);

            WorkItemRatesDataGrid.CommitEdit(
                DataGridEditingUnit.Row,
                true);

            List<WorkItemRateRow> allRows =
                WorkItemRatesDataGrid.Items
                    .OfType<WorkItemRateRow>()
                    .ToList();

            if (allRows.Count == 0)
            {
                MessageBox.Show(
                    "No work items are currently loaded.",
                    "Nothing to Save",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                return;
            }

            // Do not create assigned rate records for untouched 0 / 0 rows.
            List<WorkItemRateRow> rowsToSave =
                allRows
                    .Where(item =>
                        item.HasRate ||
                        item.RevenueRate != 0 ||
                        item.BudgetCostRate != 0 ||
                        !string.IsNullOrWhiteSpace(item.Unit) ||
                        !string.IsNullOrWhiteSpace(item.WorkCode))
                    .ToList();

            if (rowsToSave.Count == 0)
            {
                MessageBox.Show(
                    "No entered rates were found.",
                    "Nothing to Save",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                return;
            }

            try
            {
                int savedCount = 0;

                foreach (WorkItemRateRow item in rowsToSave)
                {
                    _workItemRepository.SaveRate(item);

                    item.HasRate = true;
                    savedCount++;
                }

                WorkItemRatesDataGrid.Items.Refresh();

                RateStatusTextBlock.Text =
                    $"{savedCount} work-item rate(s) saved successfully.";
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Saving stopped because an error occurred.\n\n" +
                    $"{ex.Message}",
                    "Save Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }
    }
}