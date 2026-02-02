using System.Windows;
using System.Windows.Controls;

namespace KeyPunchActivator.App.Dialogs
{
    public partial class ReportDialog : Window
    {
        public string SelectedReason { get; private set; } = "invalid_key";
        public string? Description { get; private set; }
        public bool WasSubmitted { get; private set; } = false;

        public ReportDialog(Window owner)
        {
            Owner = owner;
            InitializeComponent();
        }

        private void TitleBar_MouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (e.ChangedButton == System.Windows.Input.MouseButton.Left)
            {
                DragMove();
            }
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            WasSubmitted = false;
            DialogResult = false;
            Close();
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            WasSubmitted = false;
            DialogResult = false;
            Close();
        }

        private void SubmitButton_Click(object sender, RoutedEventArgs e)
        {
            var selectedRadio = GetSelectedRadio();
            if (selectedRadio != null)
            {
                SelectedReason = selectedRadio.Tag?.ToString() ?? "invalid_key";
            }

            Description = DescriptionBox?.Text?.Trim();
            WasSubmitted = true;
            DialogResult = true;
            Close();
        }

        private RadioButton? GetSelectedRadio()
        {
            if (InvalidKeyRadio?.IsChecked == true) return InvalidKeyRadio;
            if (ActivationFailedRadio?.IsChecked == true) return ActivationFailedRadio;
            if (WrongEditionRadio?.IsChecked == true) return WrongEditionRadio;
            if (KeyAlreadyUsedRadio?.IsChecked == true) return KeyAlreadyUsedRadio;
            if (OtherRadio?.IsChecked == true) return OtherRadio;
            return null;
        }
    }
}

