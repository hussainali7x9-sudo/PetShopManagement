using System.Windows;
using System.Windows.Input;

namespace PetShopManagement
{
    public partial class AdminLoginWindow : Window
    {
        private const string SecretCode = "PAW2026";

        public AdminLoginWindow()
        {
            InitializeComponent();
            pwdAdminCode.Focus();
        }

        private void btnUnlock_Click(object sender, RoutedEventArgs e)
        {
            if (pwdAdminCode.Password.Trim() == SecretCode)
            {
                var admin = new MainWindow();
                admin.Show();
                this.Close();
            }
            else
            {
                lblError.Text = "❌ Invalid security code. Access denied.";
                pwdAdminCode.Clear();
                pwdAdminCode.Focus();
            }
        }

        private void btnBack_Click(object sender, RoutedEventArgs e)
        {
            var role = new RoleSelectionWindow();
            role.Show();
            this.Close();
        }

        private void pwdAdminCode_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
                btnUnlock_Click(sender, e);
        }
    }
}