using System.Windows;

namespace PetShopManagement
{
    public partial class RoleSelectionWindow : Window
    {
        public RoleSelectionWindow()
        {
            InitializeComponent();
        }

        private void Admin_Click(object sender, RoutedEventArgs e)
        {
            var login = new AdminLoginWindow();
            login.Show();
            this.Close();
        }

        private void Customer_Click(object sender, RoutedEventArgs e)
        {
            var shop = new CustomerWindow();
            shop.Show();
            this.Close();
        }
    }
}