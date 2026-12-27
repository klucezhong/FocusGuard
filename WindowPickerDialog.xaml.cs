using System.Windows;
using System.Windows.Input;
using FocusGuard.Services;

namespace FocusGuard;

public partial class WindowPickerDialog : Window
{
    public ForegroundWindowInfo? SelectedWindow { get; private set; }

    public WindowPickerDialog()
    {
        InitializeComponent();
        LoadWindows();
    }

    private void LoadWindows()
    {
        WindowsList.ItemsSource = Win32Interop.GetOpenUserWindows();
    }

    private void OnRefreshClick(object sender, RoutedEventArgs e) => LoadWindows();

    private void OnDoubleClick(object sender, MouseButtonEventArgs e)
    {
        ConfirmSelection();
    }

    private void OnSelectClick(object sender, RoutedEventArgs e)
    {
        ConfirmSelection();
    }

    private void ConfirmSelection()
    {
        if (WindowsList.SelectedItem is ForegroundWindowInfo info)
        {
            SelectedWindow = info;
            DialogResult = true;
        }
        else
        {
            System.Windows.MessageBox.Show(this, "请先选择一个窗口。", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    private void OnCancelClick(object sender, RoutedEventArgs e) => DialogResult = false;
}
