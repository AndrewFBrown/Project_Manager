using Project_Manager.Desktop.Models;
using Project_Manager.Desktop.Services;
using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;

namespace Project_Manager.Desktop
{
    /// <summary>
    /// Code-behind for the Fuel Prices tab under Rates & Budget.
    /// </summary>
    public partial class MainWindow
    {
        private string? _editingFuelPricePeriodId;

        private void LoadFuelPricePeriods()
        {
            try
            {
                var periods =
                    _fuelRepository.GetFuelPricePeriods(
                        DatabaseService.DefaultProjectId);

                FuelPricePeriodsDataGrid.ItemsSource =
                    periods;

                FuelPriceStatusTextBlock.Text =
                    $"{periods.Count} fuel price period(s) loaded.";

                FuelValidFromDatePicker.SelectedDate ??=
                    DateTime.Today;

                FuelValidToDatePicker.SelectedDate ??=
                    DateTime.Today;
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Failed to load fuel price periods.\n\n{ex.Message}",
                    "Load Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void RefreshFuelPricesButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            LoadFuelPricePeriods();
        }

        private void SaveFuelPriceButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (FuelTypeComboBox.SelectedItem
                is not ComboBoxItem selectedFuelItem)
            {
                MessageBox.Show(
                    "Please select a fuel type.",
                    "Missing Fuel Type",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            string fuelType =
                selectedFuelItem.Tag?.ToString()
                ?? string.Empty;

            if (!TryReadFuelPrice(
                    FuelPriceTextBox.Text,
                    out double price))
            {
                MessageBox.Show(
                    "Please enter a valid fuel price.",
                    "Invalid Price",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            if (!FuelValidFromDatePicker
                    .SelectedDate.HasValue ||
                !FuelValidToDatePicker
                    .SelectedDate.HasValue)
            {
                MessageBox.Show(
                    "Please select both the valid-from and valid-to dates.",
                    "Missing Dates",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            DateTime validFrom =
                FuelValidFromDatePicker
                    .SelectedDate
                    .Value
                    .Date;

            DateTime validTo =
                FuelValidToDatePicker
                    .SelectedDate
                    .Value
                    .Date;

            if (validFrom > validTo)
            {
                MessageBox.Show(
                    "The valid-from date cannot be later than the valid-to date.",
                    "Invalid Date Range",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            var period =
                new FuelPricePeriod
                {
                    Id =
                        _editingFuelPricePeriodId
                        ?? string.Empty,

                    FuelType =
                        fuelType,

                    PricePerLitre =
                        price,

                    Currency =
                        "SGD",

                    ValidFrom =
                        validFrom,

                    ValidTo =
                        validTo,

                    Remarks =
                        FuelRemarksTextBox.Text.Trim()
                };

            try
            {
                _fuelRepository.SaveFuelPricePeriod(
                    DatabaseService.DefaultProjectId,
                    period);

                FuelPriceStatusTextBlock.Text =
                    $"Saved {period.FuelType} price: " +
                    $"SGD {period.PricePerLitre:N4}/L, " +
                    $"{period.ValidFrom:yyyy-MM-dd} to " +
                    $"{period.ValidTo:yyyy-MM-dd}.";

                ClearFuelPriceForm(
                    resetStatusText: false);

                LoadFuelPricePeriods();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Failed to save the fuel price period.\n\n{ex.Message}",
                    "Save Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void FuelPricePeriodsDataGrid_SelectionChanged(
            object sender,
            SelectionChangedEventArgs e)
        {
            if (FuelPricePeriodsDataGrid.SelectedItem
                is not FuelPricePeriod selectedPeriod)
            {
                return;
            }

            _editingFuelPricePeriodId =
                selectedPeriod.Id;

            foreach (object itemObject
                     in FuelTypeComboBox.Items)
            {
                if (itemObject
                    is not ComboBoxItem item)
                {
                    continue;
                }

                if (string.Equals(
                        item.Tag?.ToString(),
                        selectedPeriod.FuelType,
                        StringComparison.OrdinalIgnoreCase))
                {
                    FuelTypeComboBox.SelectedItem =
                        item;

                    break;
                }
            }

            FuelPriceTextBox.Text =
                selectedPeriod.PricePerLitre
                    .ToString(
                        "0.####",
                        CultureInfo.InvariantCulture);

            FuelValidFromDatePicker.SelectedDate =
                selectedPeriod.ValidFrom;

            FuelValidToDatePicker.SelectedDate =
                selectedPeriod.ValidTo;

            FuelRemarksTextBox.Text =
                selectedPeriod.Remarks;

            FuelPriceStatusTextBlock.Text =
                $"Editing {selectedPeriod.FuelType}: " +
                $"{selectedPeriod.ValidFrom:yyyy-MM-dd} to " +
                $"{selectedPeriod.ValidTo:yyyy-MM-dd}.";
        }

        private void ClearFuelPriceButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            ClearFuelPriceForm();
        }

        private void ClearFuelPriceForm(
            bool resetStatusText = true)
        {
            _editingFuelPricePeriodId =
                null;

            FuelTypeComboBox.SelectedIndex =
                0;

            FuelPriceTextBox.Clear();
            FuelRemarksTextBox.Clear();

            FuelValidFromDatePicker.SelectedDate =
                DateTime.Today;

            FuelValidToDatePicker.SelectedDate =
                DateTime.Today;

            FuelPricePeriodsDataGrid.SelectedItem =
                null;

            if (resetStatusText)
            {
                FuelPriceStatusTextBlock.Text =
                    "Ready to enter a new fuel price period.";
            }
        }

        private void DeleteFuelPriceButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (FuelPricePeriodsDataGrid.SelectedItem
                is not FuelPricePeriod selectedPeriod)
            {
                MessageBox.Show(
                    "Please select a fuel price period.",
                    "No Selection",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            MessageBoxResult confirmation =
                MessageBox.Show(
                    $"Delete the {selectedPeriod.FuelType} price period " +
                    $"from {selectedPeriod.ValidFrom:yyyy-MM-dd} " +
                    $"to {selectedPeriod.ValidTo:yyyy-MM-dd}?",
                    "Delete Fuel Price",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);

            if (confirmation !=
                MessageBoxResult.Yes)
            {
                return;
            }

            try
            {
                _fuelRepository.DeleteFuelPricePeriod(
                    selectedPeriod.Id);

                ClearFuelPriceForm(
                    resetStatusText: false);

                LoadFuelPricePeriods();

                FuelPriceStatusTextBlock.Text =
                    "Fuel price period deleted.";
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Failed to delete the fuel price period.\n\n{ex.Message}",
                    "Delete Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private static bool TryReadFuelPrice(
            string text,
            out double price)
        {
            if (double.TryParse(
                    text,
                    NumberStyles.Float,
                    CultureInfo.InvariantCulture,
                    out price))
            {
                return price >= 0;
            }

            if (double.TryParse(
                    text,
                    NumberStyles.Float,
                    CultureInfo.CurrentCulture,
                    out price))
            {
                return price >= 0;
            }

            price = 0;
            return false;
        }

        private void LoadEquipmentFuelTypes()
        {
            try
            {
                int createdCount =
                    _fuelRepository.SyncEquipmentFuelTypes(
                        DatabaseService.DefaultProjectId);

                var mappings =
                    _fuelRepository.GetEquipmentFuelTypes(
                        DatabaseService.DefaultProjectId);

                EquipmentFuelTypesDataGrid.ItemsSource =
                    mappings;

                EquipmentFuelTypeStatusTextBlock.Text =
                    createdCount > 0
                        ? $"{createdCount} new equipment mapping(s) created. " +
                          $"{mappings.Count} total mappings loaded."
                        : $"{mappings.Count} equipment mapping(s) loaded.";
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Failed to load equipment fuel types.\n\n{ex.Message}",
                    "Load Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void RefreshEquipmentFuelTypesButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            LoadEquipmentFuelTypes();
        }

        private void SaveSelectedEquipmentFuelTypeButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            EquipmentFuelTypesDataGrid.CommitEdit(
                DataGridEditingUnit.Cell,
                true);

            EquipmentFuelTypesDataGrid.CommitEdit(
                DataGridEditingUnit.Row,
                true);

            if (EquipmentFuelTypesDataGrid.SelectedItem
                is not EquipmentFuelTypeRow selectedItem)
            {
                MessageBox.Show(
                    "Please select an equipment row.",
                    "No Equipment Selected",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            try
            {
                string equipmentName =
                    selectedItem.EquipmentName;

                string fuelType =
                    selectedItem.FuelType;

                _fuelRepository.SaveEquipmentFuelType(
                    selectedItem);

                LoadEquipmentFuelTypes();

                EquipmentFuelTypeStatusTextBlock.Text =
                    $"{equipmentName} mapped to {fuelType}.";
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Failed to save the equipment fuel type.\n\n" +
                    $"{ex.Message}",
                    "Save Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }
    }
}