using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace PetShopManagement
{
    public partial class MainWindow : Window
    {
        private string? _lastPetName = null;

        public MainWindow()
        {
            InitializeComponent();
            Try(() =>
            {
                Database.Initialize();
                LoadData();
                AppendBot("PAW AI: Welcome to Paw Paradise! Ask me about any pet, totals, low stock, appointments, sales, or tell me to update stock.");
            });
        }

        void LoadData()
        {
            var all = Database.GetAll();
            var sales = Database.GetSales();
            string key = txtSearch.Text.Trim();

            var filtered = all
                .Where(p => p.Name.Contains(key, StringComparison.OrdinalIgnoreCase)
                         || p.Type.Contains(key, StringComparison.OrdinalIgnoreCase)
                         || p.Breed.Contains(key, StringComparison.OrdinalIgnoreCase))
                .OrderBy(p => p.Id)
                .ToList();

            grid.ItemsSource = filtered;
            gridStock.ItemsSource = all.OrderBy(p => p.Stock).ToList();
            gridSales.ItemsSource = sales;
            gridAppointments.ItemsSource = Database.GetAppointments();

            lblDashPets.Text = all.Count.ToString();
            lblDashStock.Text = all.Sum(p => p.Stock).ToString();
            lblDashValue.Text = $"Rs {all.Sum(p => p.Price * p.Stock):N0}";
            lblDashSales.Text = $"Rs {sales.Sum(s => s.TotalPrice):N0}";

            cmbSalePet.ItemsSource = all.Select(p => p.Name).ToList();
            if (cmbSalePet.Items.Count > 0 && cmbSalePet.SelectedIndex < 0)
                cmbSalePet.SelectedIndex = 0;

            DrawModernAnalytics(all.ToList());
        }

        void DrawModernAnalytics(List<Pet> pets)
        {
            donutCanvas.Children.Clear();
            rankedBarsPanel.Children.Clear();

            if (pets.Count == 0) return;

            double totalVal = (double)pets.Sum(p => p.Price * p.Stock);
            if (totalVal <= 0) totalVal = 1;

            Color[] palette =
            {
                Color.FromRgb(253, 139, 42),
                Color.FromRgb(116, 213, 198),
                Color.FromRgb(251, 217, 90),
                Color.FromRgb(232, 165, 75),
                Color.FromRgb(95, 178, 168),
                Color.FromRgb(240, 190, 110)
            };

            double radius = 92;
            double center = 120;
            double angle = -90;

            for (int i = 0; i < pets.Count; i++)
            {
                var p = pets[i];
                double val = (double)(p.Price * p.Stock);
                double sweep = (val / totalVal) * 360.0;
                if (sweep < 0.5) sweep = 0.5;

                double radStart = angle * Math.PI / 180.0;
                double radEnd = (angle + sweep - 1.2) * Math.PI / 180.0;

                Point startPt = new Point(center + radius * Math.Cos(radStart), center + radius * Math.Sin(radStart));
                Point endPt = new Point(center + radius * Math.Cos(radEnd), center + radius * Math.Sin(radEnd));

                bool isLargeArc = sweep > 180;

                var figure = new PathFigure { StartPoint = startPt };
                figure.Segments.Add(new ArcSegment(endPt, new Size(radius, radius), 0, isLargeArc, SweepDirection.Clockwise, true));
                figure.Segments.Add(new LineSegment(new Point(center, center), true));

                var geo = new PathGeometry();
                geo.Figures.Add(figure);

                var slice = new Path
                {
                    Data = geo,
                    Fill = new SolidColorBrush(palette[i % palette.Length]),
                    Stroke = new SolidColorBrush(Color.FromRgb(255, 253, 249)),
                    StrokeThickness = 2
                };
                donutCanvas.Children.Add(slice);

                angle += sweep;
            }

            var hole = new Ellipse
            {
                Width = 115,
                Height = 115,
                Fill = new SolidColorBrush(Color.FromRgb(255, 253, 249)),
                Stroke = new SolidColorBrush(Color.FromRgb(243, 222, 192)),
                StrokeThickness = 2
            };
            Canvas.SetLeft(hole, center - 57.5);
            Canvas.SetTop(hole, center - 57.5);
            donutCanvas.Children.Add(hole);

            var centerVal = new TextBlock
            {
                Text = $"Rs {totalVal:N0}",
                Foreground = new SolidColorBrush(Color.FromRgb(58, 42, 30)),
                FontWeight = FontWeights.Bold,
                FontSize = 14,
                Width = 110,
                TextAlignment = TextAlignment.Center
            };
            Canvas.SetLeft(centerVal, center - 55);
            Canvas.SetTop(centerVal, center - 14);
            donutCanvas.Children.Add(centerVal);

            var centerSub = new TextBlock
            {
                Text = "TOTAL VALUE",
                Foreground = new SolidColorBrush(Color.FromRgb(140, 110, 83)),
                FontSize = 10,
                Width = 110,
                TextAlignment = TextAlignment.Center
            };
            Canvas.SetLeft(centerSub, center - 55);
            Canvas.SetTop(centerSub, center + 6);
            donutCanvas.Children.Add(centerSub);

            var ordered = pets.OrderByDescending(p => p.Price * p.Stock).ToList();
            double maxItemVal = Math.Max(1, (double)ordered.Max(p => p.Price * p.Stock));

            foreach (var p in ordered)
            {
                double val = (double)(p.Price * p.Stock);
                double pct = (val / totalVal) * 100;
                double barWidthPct = (val / maxItemVal) * 260;

                var itemPanel = new StackPanel { Margin = new Thickness(0, 0, 0, 14) };

                var headerGrid = new Grid { Margin = new Thickness(0, 0, 0, 4) };
                headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                var title = new TextBlock
                {
                    Text = $"{p.Name}  ({p.Type} • Stk {p.Stock})",
                    Foreground = new SolidColorBrush(Color.FromRgb(58, 42, 30)),
                    FontSize = 13,
                    FontWeight = FontWeights.SemiBold
                };
                var valueTxt = new TextBlock
                {
                    Text = $"Rs {val:N0}  ({pct:0.0}%)",
                    Foreground = new SolidColorBrush(Color.FromRgb(230, 118, 24)),
                    FontSize = 12,
                    FontWeight = FontWeights.Bold
                };
                Grid.SetColumn(valueTxt, 1);
                headerGrid.Children.Add(title);
                headerGrid.Children.Add(valueTxt);

                var track = new Border
                {
                    Height = 10,
                    CornerRadius = new CornerRadius(5),
                    Background = new SolidColorBrush(Color.FromRgb(243, 222, 192))
                };

                var fill = new Border
                {
                    Height = 10,
                    Width = Math.Max(12, barWidthPct),
                    CornerRadius = new CornerRadius(5),
                    HorizontalAlignment = HorizontalAlignment.Left,
                    Background = new LinearGradientBrush(
                        Color.FromRgb(253, 139, 42),
                        Color.FromRgb(116, 213, 198),
                        new Point(0, 0), new Point(1, 0))
                };

                var barGrid = new Grid();
                barGrid.Children.Add(track);
                barGrid.Children.Add(fill);

                itemPanel.Children.Add(headerGrid);
                itemPanel.Children.Add(barGrid);
                rankedBarsPanel.Children.Add(itemPanel);
            }
        }

        private void Window_SizeChanged(object sender, SizeChangedEventArgs e) { }

        void Try(Action action)
        {
            try { action(); }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Error"); }
        }

        void AppendBot(string message)
        {
            txtChatLog.AppendText(message + Environment.NewLine + Environment.NewLine);
            txtChatLog.ScrollToEnd();
        }

        Pet? ReadForm()
        {
            if (string.IsNullOrWhiteSpace(txtName.Text) || string.IsNullOrWhiteSpace(txtType.Text)
                || string.IsNullOrWhiteSpace(txtBreed.Text)
                || !int.TryParse(txtAge.Text, out int age) || age < 0 || age > 100
                || !decimal.TryParse(txtPrice.Text, out decimal price) || price <= 0
                || !int.TryParse(txtStock.Text, out int stock) || stock < 0)
            {
                MessageBox.Show("Enter valid Name, Type, Breed, Age (0-100), Price (>0), Stock (>=0).", "Validation");
                return null;
            }

            return new Pet
            {
                Name = txtName.Text.Trim(),
                Type = txtType.Text.Trim(),
                Breed = txtBreed.Text.Trim(),
                Age = age,
                Price = price,
                Stock = stock
            };
        }

        private void Nav_Checked(object sender, RoutedEventArgs e)
        {
            if (secOverview == null || mainScroll == null) return;

            FrameworkElement target = secOverview;
            if (navInventory.IsChecked == true) target = secInventory;
            else if (navStock.IsChecked == true) target = secStock;
            else if (navSales.IsChecked == true) target = secSales;
            else if (navAppointments.IsChecked == true) target = secAppointments;

            target.BringIntoView();
        }

        private void btnLogout_Click(object sender, RoutedEventArgs e)
        {
            var role = new RoleSelectionWindow();
            role.Show();
            this.Close();
        }

        private void btnSearch_Click(object sender, RoutedEventArgs e) => Try(LoadData);

        private void btnClear_Click(object sender, RoutedEventArgs e)
        {
            txtName.Clear(); txtType.Clear(); txtBreed.Clear();
            txtAge.Clear(); txtPrice.Clear(); txtStock.Clear();
            txtSearch.Clear();
            grid.SelectedItem = null;
            LoadData();
        }

        private void grid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (grid.SelectedItem is Pet p)
            {
                txtName.Text = p.Name;
                txtType.Text = p.Type;
                txtBreed.Text = p.Breed;
                txtAge.Text = p.Age.ToString();
                txtPrice.Text = p.Price.ToString();
                txtStock.Text = p.Stock.ToString();
            }
        }

        private void btnAdd_Click(object sender, RoutedEventArgs e)
        {
            Try(() =>
            {
                var p = ReadForm();
                if (p == null) return;
                Database.Add(p);
                LoadData();
                btnClear_Click(sender, e);
            });
        }

        private void btnUpdate_Click(object sender, RoutedEventArgs e)
        {
            Try(() =>
            {
                if (grid.SelectedItem is not Pet selected)
                {
                    MessageBox.Show("Select a pet row in Inventory List first.");
                    return;
                }
                var edited = ReadForm();
                if (edited == null) return;
                edited.Id = selected.Id;
                Database.Update(edited);
                LoadData();
            });
        }

        private void btnDelete_Click(object sender, RoutedEventArgs e)
        {
            Try(() =>
            {
                if (grid.SelectedItem is not Pet selected)
                {
                    MessageBox.Show("Select a pet row in Inventory List first.");
                    return;
                }
                Database.Delete(selected.Id);
                LoadData();
            });
        }

        private void btnRecordSale_Click(object sender, RoutedEventArgs e)
        {
            Try(() =>
            {
                if (cmbSalePet.SelectedItem is not string petName)
                {
                    MessageBox.Show("Select a pet.");
                    return;
                }
                var pet = Database.GetAll().FirstOrDefault(p => p.Name == petName);
                if (pet == null) return;

                if (!int.TryParse(txtSaleQty.Text, out int qty) || qty <= 0)
                {
                    MessageBox.Show("Enter valid quantity.");
                    return;
                }
                if (pet.Stock < qty)
                {
                    MessageBox.Show($"Not enough stock! Only {pet.Stock} left.");
                    return;
                }

                pet.Stock -= qty;
                Database.Update(pet);
                Database.RecordSale(pet.Name, qty, pet.Price * qty);
                txtSaleQty.Clear();
                LoadData();
                AppendBot($"PAW AI: Sold {qty}x {pet.Name} for Rs {pet.Price * qty:N0}. Remaining stock: {pet.Stock}.");
            });
        }

        private void btnAskBot_Click(object sender, RoutedEventArgs e)
        {
            string q = txtBotInput.Text.Trim();
            if (string.IsNullOrEmpty(q)) return;
            txtBotInput.Clear();
            AppendBot("YOU: " + q);

            try
            {
                string reply = GenerateAIResponse(q);
                AppendBot("PAW AI: " + reply);
            }
            catch (Exception ex)
            {
                AppendBot("PAW AI: Sorry, I hit an error: " + ex.Message);
            }
        }

        private string GenerateAIResponse(string input)
        {
            string lower = input.ToLowerInvariant();
            var pets = Database.GetAll();
            var sales = Database.GetSales();
            var appts = Database.GetAppointments();

            if (Regex.IsMatch(lower, @"\b(hi|hello|hey|yo|salam|greetings)\b"))
            {
                if (lower.Contains("how") || lower.Contains("r u") || lower.Contains("are you"))
                    return "I'm running perfectly and connected to your database! How can I help you with the pet shop?";
                return "Hello! How can I help you manage Paw Paradise today? You can ask me about any pet, stock, appointments, sales, or tell me to update stock.";
            }
            if (lower.Contains("how are you") || lower.Contains("how r u") || lower.Contains("how r you"))
                return "I'm running smoothly and watching your inventory live. What would you like to know about the pets?";

            if (lower.Contains("thank"))
                return "You're very welcome! Let me know if you need anything else.";

            if (lower.Contains("appoint") || lower.Contains("visit"))
            {
                return appts.Any()
                    ? $"There are {appts.Count} store visit appointments booked. Latest: {appts[0].CustomerName} on {appts[0].VisitDate} ({appts[0].TimeSlot}) for {appts[0].PetName}."
                    : "No store visit appointments booked yet.";
            }

            if (lower.Contains("help") || lower.Contains("what can you do") || lower.Contains("who are you"))
                return "I'm your PAW AI assistant. I can check inventory, find any pet by name, tell you total stock/value/sales, show customer appointments, list low-stock pets, and update stock via chat.";

            if (lower.Contains("what is happening") || lower.Contains("what's happening") ||
                lower.Contains("status") || lower.Contains("overview") || lower.Contains("summary") ||
                (lower.Contains("tell me") && lower.Contains("pet")) ||
                (lower.Contains("about") && lower.Contains("pets")))
            {
                var names = pets.Select(p => $"{p.Name} ({p.Type}, {p.Breed}, Stk {p.Stock})").ToList();
                decimal totalVal = pets.Sum(p => p.Price * p.Stock);
                int totalStock = pets.Sum(p => p.Stock);
                return $"Here's what's happening in the shop right now: {pets.Count} pets, {totalStock} total stock units, inventory value Rs {totalVal:N0}, {appts.Count} appointments. Pets: {string.Join(", ", names)}.";
            }

            var stockChange = Regex.Match(lower, @"(add|increase|put|give|remove|decrease|subtract)\s+(\d+)\s+(?:stock\s+)?(?:to|from)?\s*([a-z0-9 ]+)");
            if (stockChange.Success)
            {
                int delta = int.Parse(stockChange.Groups[2].Value);
                string sign = stockChange.Groups[1].Value;
                if (sign.StartsWith("rem") || sign.StartsWith("dec") || sign.StartsWith("sub"))
                    delta = -delta;

                string target = stockChange.Groups[3].Value.Trim();
                var pet = pets.FirstOrDefault(p => p.Name.ToLowerInvariant() == target)
                       ?? pets.FirstOrDefault(p => p.Name.ToLowerInvariant().Contains(target));

                if (pet != null)
                {
                    if (pet.Stock + delta < 0)
                        return $"{pet.Name} only has {pet.Stock} in stock, cannot remove {Math.Abs(delta)}.";

                    pet.Stock += delta;
                    Database.Update(pet);
                    LoadData();
                    return $"Done! {pet.Name} stock is now {pet.Stock}.";
                }
                return $"I couldn't find a pet matching '{target}'.";
            }

            var matchedPet = pets.FirstOrDefault(p => lower.Contains(p.Name.ToLowerInvariant()));
            if (matchedPet != null)
            {
                _lastPetName = matchedPet.Name;

                if (lower.Contains("price") || lower.Contains("cost") || lower.Contains("how much"))
                    return $"{matchedPet.Name} ({matchedPet.Breed}, {matchedPet.Type}) costs Rs {matchedPet.Price:N0}.";

                if (lower.Contains("stock") || lower.Contains("how many"))
                    return $"{matchedPet.Name} currently has {matchedPet.Stock} units in stock, valued at Rs {matchedPet.Price * matchedPet.Stock:N0} total.";

                return $"{matchedPet.Name} is a {matchedPet.Age}-year-old {matchedPet.Type} ({matchedPet.Breed}). Price: Rs {matchedPet.Price:N0}, Stock: {matchedPet.Stock}, Total Value: Rs {matchedPet.Price * matchedPet.Stock:N0}.";
            }

            if ((lower.Contains("it") || lower.Contains("its") || lower.Contains("that pet")) && _lastPetName != null)
            {
                var last = pets.FirstOrDefault(p => p.Name == _lastPetName);
                if (last != null)
                    return $"For {last.Name}: Price Rs {last.Price:N0}, Stock {last.Stock}, Age {last.Age}, Breed {last.Breed}, Total Value Rs {last.Price * last.Stock:N0}.";
            }

            if (lower.Contains("low stock") || (lower.Contains("stock") && lower.Contains("low")))
            {
                var low = pets.Where(p => p.Stock <= 3).Select(p => $"{p.Name} ({p.Stock})").ToList();
                return low.Any()
                    ? "Low stock warning (<= 3 units): " + string.Join(", ", low) + "."
                    : "No low-stock pets right now. All pets have more than 3 units.";
            }

            if (lower.Contains("cheapest") || lower.Contains("lowest price") || lower.Contains("least expensive"))
            {
                var c = pets.OrderBy(p => p.Price).FirstOrDefault();
                return c != null ? $"The cheapest pet is {c.Name} ({c.Breed}) at Rs {c.Price:N0}." : "No pets in database.";
            }
            if (lower.Contains("expensive") || lower.Contains("highest price") || lower.Contains("most costly"))
            {
                var e2 = pets.OrderByDescending(p => p.Price).FirstOrDefault();
                return e2 != null ? $"The most expensive pet is {e2.Name} ({e2.Breed}) at Rs {e2.Price:N0}." : "No pets in database.";
            }

            if (lower.Contains("value") || lower.Contains("worth"))
                return $"Total inventory value is Rs {pets.Sum(p => p.Price * p.Stock):N0} across {pets.Count} pets.";
            if (lower.Contains("total stock") || lower.Contains("how many stock"))
                return $"There are {pets.Sum(p => p.Stock)} total stock units across all pets.";
            if (lower.Contains("how many pet") || lower.Contains("total pet") || lower.Contains("list") || lower.Contains("all pets"))
            {
                var names = pets.Select(p => $"{p.Name} ({p.Type}, Stk {p.Stock})").ToList();
                return $"Current pets: {string.Join(", ", names)}. Total value: Rs {pets.Sum(p => p.Price * p.Stock):N0}.";
            }

            if (lower.Contains("sale") || lower.Contains("revenue") || lower.Contains("sold"))
            {
                return sales.Any()
                    ? $"Recorded sales: {sales.Count} transactions totaling Rs {sales.Sum(s => s.TotalPrice):N0}."
                    : "No sales have been recorded yet.";
            }

            return "I didn't quite catch that. Try asking: \"what is happening\", \"appointments\", \"tell me about the pets\", \"how much is Buddy\", or \"add 5 stock to Milo\".";
        }
    }
}