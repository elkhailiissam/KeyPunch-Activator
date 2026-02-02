using System.Windows;
using System.Windows.Input;

namespace KeyPunchActivator.App.Dialogs
{
    public partial class ErrorDialog : Window
    {
        public ErrorDialog(Window? owner, string title, string message)
        {
            InitializeComponent();
            Owner = owner;
            TitleText.Text = title;
            MessageText.Text = message;
        }

        private void TitleBar_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left)
                DragMove();
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private void OkButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = true;
            Close();
        }

    }
}

