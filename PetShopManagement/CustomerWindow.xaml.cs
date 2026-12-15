using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace PetShopManagement
{
    public partial class CustomerWindow : Window
    {
        private List<Pet> _cart = new List<Pet>();

        public CustomerWindow()
        {
            InitializeComponent();
            Database.Initialize();
            LoadStorePets();
            LoadAppointments();
            RefreshCart();
            txtApptDate.Text = DateTime.Now.AddDays(1).ToString("yyyy-MM-dd");
            AppendCustChat("Store AI: Hello! Ask me for 'cheap dog', 'cats', 'rabbits', 'birds', or 'book visit'.");
        }

        void LoadStorePets(string search = "", string type = "All")
        {
            var all = Database.GetAll();
            var pets = all
                .Where(p => p.Stock > 0)
                .Where(p => type == "All" || p.Type.Equals(type, StringComparison.OrdinalIgnoreCase))
                .Where(p => string.IsNullOrWhiteSpace(search)
                         || p.Name.Contains(search, StringComparison.OrdinalIgnoreCase)
                         || p.Breed.Contains(search, StringComparison.OrdinalIgnoreCase)
                         || p.Type.Contains(search, StringComparison.OrdinalIgnoreCase))
                .ToList();

            lblCatalogCount.Text = $"Available Pets for Adoption & Purchase ({pets.Count})";

            var apptNames = all.Select(p => p.Name).ToList();
            apptNames.Insert(0, "General Store Visit");
            cmbApptPet.ItemsSource = apptNames;
            if (cmbApptPet.SelectedIndex < 0)
                cmbApptPet.SelectedIndex = 0;

            petsCardsPanel.Children.Clear();

            foreach (var p in pets)
            {
                var card = new Border
                {
                    Width = 250,
                    Margin = new Thickness(0, 0, 14, 14),
                    Background = new SolidColorBrush(Color.FromRgb(255, 247, 235)),
                    BorderBrush = new SolidColorBrush(Color.FromRgb(243, 222, 192)),
                    BorderThickness = new Thickness(1.5),
                    CornerRadius = new CornerRadius(16),
                    Padding = new Thickness(14)
                };

                var sp = new StackPanel();

                var imgBorder = new Border
                {
                    Height = 130,
                    CornerRadius = new CornerRadius(12),
                    Background = new SolidColorBrush(Color.FromRgb(255, 234, 207)),
                    Margin = new Thickness(0, 0, 0, 10)
                };

                string[] candidates =
                {
                    Path.Combine(AppContext.BaseDirectory, $"{p.Name}.jpg"),
                    Path.Combine(AppContext.BaseDirectory, "Images", $"{p.Name}.jpg"),
                    Path.Combine(AppContext.BaseDirectory, $"{p.Type}.jpg"),
                    Path.Combine(AppContext.BaseDirectory, "animal.jpg")
                };

                bool loaded = false;
                foreach (var path in candidates)
                {
                    if (File.Exists(path))
                    {
                        var bmp = new System.Windows.Media.Imaging.BitmapImage(new Uri(path, UriKind.Absolute));
                        imgBorder.Child = new Image { Source = bmp, Stretch = Stretch.Uniform, Margin = new Thickness(4) };
                        loaded = true;
                        break;
                    }
                }

                if (!loaded)
                {
                    string[] resCandidates = { $"{p.Name}.jpg", $"{p.Type}.jpg", "animal.jpg" };
                    foreach (var file in resCandidates)
                    {
                        try
                        {
                            var bmp = new System.Windows.Media.Imaging.BitmapImage(
                                new Uri($"pack://application:,,,/{file}", UriKind.Absolute));
                            imgBorder.Child = new Image { Source = bmp, Stretch = Stretch.Uniform, Margin = new Thickness(4) };
                            loaded = true;
                            break;
                        }
                        catch { }
                    }
                }

                if (!loaded)
                {
                    string icon = p.Type.ToLower().Contains("cat") ? "🐱 "
                                : p.Type.ToLower().Contains("rabbit") ? "🐰 "
                                : p.Type.ToLower().Contains("bird") ? "🦜 "
                                : "🐾 ";

                    imgBorder.Child = new TextBlock
                    {
                        Text = icon + p.Type,
                        FontSize = 22,
                        FontWeight = FontWeights.Bold,
                        Foreground = new SolidColorBrush(Color.FromRgb(58, 42, 30)),
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center
                    };
                }

                var name = new TextBlock
                {
                    Text = p.Name,
                    FontSize = 17,
                    FontWeight = FontWeights.Bold,
                    Foreground = new SolidColorBrush(Color.FromRgb(58, 42, 30))
                };

                var breed = new TextBlock
                {
                    Text = $"{p.Type} • {p.Breed} • {p.Age} yrs",
                    FontSize = 12,
                    Foreground = new SolidColorBrush(Color.FromRgb(140, 110, 83)),
                    Margin = new Thickness(0, 2, 0, 6)
                };

                var price = new TextBlock
                {
                    Text = $"Rs {p.Price:N0}  ({p.Stock} available)",
                    FontSize = 14,
                    FontWeight = FontWeights.Bold,
                    Foreground = new SolidColorBrush(Color.FromRgb(230, 118, 24)),
                    Margin = new Thickness(0, 0, 0, 10)
                };

                var buyBtn = new Button
                {
                    Content = "🛒 Add to Cart",
                    Style = (Style)FindResource("OrangeBtn")
                };

                var capturedPet = p;
                buyBtn.Click += (s, e) => AddToCart(capturedPet);

                sp.Children.Add(imgBorder);
                sp.Children.Add(name);
                sp.Children.Add(breed);
                sp.Children.Add(price);
                sp.Children.Add(buyBtn);
                card.Child = sp;

                petsCardsPanel.Children.Add(card);
            }
        }

        void LoadAppointments()
        {
            if (myAppointmentsPanel == null) return;
            myAppointmentsPanel.Children.Clear();

            var appts = Database.GetAppointments();
            if (appts.Count == 0)
            {
                myAppointmentsPanel.Children.Add(new TextBlock
                {
                    Text = "No store visit appointments booked yet. Use the form above to schedule your visit!",
                    Foreground = new SolidColorBrush(Color.FromRgb(140, 110, 83)),
                    FontSize = 12.5,
                    Margin = new Thickness(0, 4, 0, 0)
                });
                return;
            }

            foreach (var a in appts)
            {
                var rowCard = new Border
                {
                    Background = new SolidColorBrush(Color.FromRgb(255, 253, 249)),
                    BorderBrush = new SolidColorBrush(Color.FromRgb(234, 210, 177)),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(10),
                    Padding = new Thickness(12, 8, 12, 8),
                    Margin = new Thickness(0, 0, 0, 8)
                };

                var g = new Grid();
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                var info = new StackPanel();
                info.Children.Add(new TextBlock
                {
                    Text = $"📅 {a.VisitDate} ({a.TimeSlot}) — Meet: {a.PetName}",
                    Foreground = new SolidColorBrush(Color.FromRgb(58, 42, 30)),
                    FontWeight = FontWeights.Bold,
                    FontSize = 13
                });
                info.Children.Add(new TextBlock
                {
                    Text = $"Customer: {a.CustomerName} • Phone: {a.Phone} • Status: {a.Status}",
                    Foreground = new SolidColorBrush(Color.FromRgb(140, 110, 83)),
                    FontSize = 11.5,
                    Margin = new Thickness(0, 2, 0, 0)
                });

                var cancelBtn = new Button
                {
                    Content = "Cancel",
                    Style = (Style)FindResource("DangerBtn"),
                    VerticalAlignment = VerticalAlignment.Center
                };
                var capturedId = a.Id;
                cancelBtn.Click += (s, e) =>
                {
                    Database.DeleteAppointment(capturedId);
                    LoadAppointments();
                    AppendCustChat("Appointment cancelled.");
                };

                Grid.SetColumn(cancelBtn, 1);
                g.Children.Add(info);
                g.Children.Add(cancelBtn);
                rowCard.Child = g;
                myAppointmentsPanel.Children.Add(rowCard);
            }
        }

        private void btnBookAppointment_Click(object sender, RoutedEventArgs e)
        {
            string name = txtApptName.Text.Trim();
            string phone = txtApptPhone.Text.Trim();
            string pet = cmbApptPet.SelectedItem?.ToString() ?? "General Store Visit";
            string date = txtApptDate.Text.Trim();
            string time = (cmbApptTime.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "10:00 AM - 12:00 PM";

            if (string.IsNullOrWhiteSpace(name)) { MessageBox.Show("Please enter your name."); return; }
            if (!Regex.IsMatch(phone, @"^03\d{9}$")) { MessageBox.Show("Enter valid 11-digit phone starting with 03."); return; }
            if (!DateTime.TryParse(date, out _)) { MessageBox.Show("Enter valid date (YYYY-MM-DD)."); return; }

            try
            {
                Database.AddAppointment(new AppointmentRecord
                {
                    CustomerName = name,
                    Phone = phone,
                    PetName = pet,
                    VisitDate = date,
                    TimeSlot = time,
                    Status = "Confirmed"
                });

                txtApptName.Clear();
                txtApptPhone.Clear();
                LoadAppointments();
                AppendCustChat($"Store Visit confirmed for {name} on {date} ({time}) to meet {pet}!");
                MessageBox.Show($"✅ Store Visit Appointment Confirmed!\n\nName: {name}\nDate: {date}\nTime: {time}\nPet: {pet}",
                    "PAW PARADISE — Visit Confirmed", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Could not book appointment: " + ex.Message);
            }
        }

        void AddToCart(Pet p)
        {
            var existing = _cart.FirstOrDefault(x => x.Id == p.Id);
            if (existing != null)
            {
                if (existing.Stock >= p.Stock) { MessageBox.Show("No more stock available."); return; }
                existing.Stock++;
            }
            else
            {
                _cart.Add(new Pet
                {
                    Id = p.Id,
                    Name = p.Name,
                    Type = p.Type,
                    Breed = p.Breed,
                    Age = p.Age,
                    Price = p.Price,
                    Stock = 1
                });
            }
            RefreshCart();
        }

        void RefreshCart()
        {
            cartItemsPanel.Children.Clear();
            decimal total = 0;
            int totalUnits = 0;

            if (_cart.Count == 0)
            {
                var emptyPanel = new StackPanel { Margin = new Thickness(10) };
                emptyPanel.Children.Add(new TextBlock
                {
                    Text = "🛒 Your cart is waiting for a furry friend!",
                    FontSize = 14,
                    FontWeight = FontWeights.Bold,
                    Foreground = new SolidColorBrush(Color.FromRgb(58, 42, 30)),
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 0, 0, 6)
                });
                emptyPanel.Children.Add(new TextBlock
                {
                    Text = "• Buddy (Dog) — Rs 45,000\n• Milo (Cat) — Rs 25,000\n• Snowy (Rabbit) — Rs 12,000\n• Kiwi (Bird) — Rs 5,000\n\nClick any orange 'Add to Cart' button!",
                    FontSize = 12,
                    Foreground = new SolidColorBrush(Color.FromRgb(125, 107, 93)),
                    LineHeight = 20,
                    TextWrapping = TextWrapping.Wrap
                });
                cartItemsPanel.Children.Add(emptyPanel);
            }
            else
            {
                foreach (var item in _cart)
                {
                    decimal line = item.Price * item.Stock;
                    total += line;
                    totalUnits += item.Stock;

                    var itemCard = new Border
                    {
                        Background = new SolidColorBrush(Color.FromRgb(255, 247, 235)),
                        BorderBrush = new SolidColorBrush(Color.FromRgb(243, 222, 192)),
                        BorderThickness = new Thickness(1),
                        CornerRadius = new CornerRadius(12),
                        Padding = new Thickness(10),
                        Margin = new Thickness(0, 0, 0, 8)
                    };

                    var grid = new Grid();
                    grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                    grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                    var info = new StackPanel();
                    info.Children.Add(new TextBlock
                    {
                        Text = $"{item.Name} ({item.Type})",
                        FontSize = 14,
                        FontWeight = FontWeights.Bold,
                        Foreground = new SolidColorBrush(Color.FromRgb(58, 42, 30))
                    });
                    info.Children.Add(new TextBlock
                    {
                        Text = $"{item.Breed} • Qty: {item.Stock} x Rs {item.Price:N0}",
                        FontSize = 11.5,
                        Foreground = new SolidColorBrush(Color.FromRgb(140, 110, 83)),
                        Margin = new Thickness(0, 2, 0, 2)
                    });
                    info.Children.Add(new TextBlock
                    {
                        Text = $"Subtotal: Rs {line:N0}",
                        FontSize = 13,
                        FontWeight = FontWeights.Bold,
                        Foreground = new SolidColorBrush(Color.FromRgb(230, 118, 24))
                    });

                    var btnPanel = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                    var captured = item;

                    var minusBtn = new Button
                    {
                        Content = "−",
                        Style = (Style)FindResource("CreamBtn"),
                        Width = 30,
                        Height = 24,
                        Margin = new Thickness(0, 0, 0, 4)
                    };
                    minusBtn.Click += (s, e) =>
                    {
                        if (captured.Stock > 1) captured.Stock--;
                        else _cart.Remove(captured);
                        RefreshCart();
                    };

                    var removeBtn = new Button
                    {
                        Content = "✕",
                        Style = (Style)FindResource("DangerBtn"),
                        Width = 30
                    };
                    removeBtn.Click += (s, e) =>
                    {
                        _cart.Remove(captured);
                        RefreshCart();
                    };

                    btnPanel.Children.Add(minusBtn);
                    btnPanel.Children.Add(removeBtn);

                    Grid.SetColumn(btnPanel, 1);
                    grid.Children.Add(info);
                    grid.Children.Add(btnPanel);
                    itemCard.Child = grid;
                    cartItemsPanel.Children.Add(itemCard);
                }
            }

            string itemWord = _cart.Count == 1 ? "item" : "items";
            string petWord = totalUnits == 1 ? "pet" : "pets";
            lblCartCount.Text = $"{_cart.Count} {itemWord} • {totalUnits} {petWord}";
            lblCartTotal.Text = $"Rs {total:N0}";
            lblCartSummary.Text = _cart.Count == 0
                ? "No pets in cart yet — add a dog, cat, rabbit, or bird!"
                : $"Ready to adopt {totalUnits} {petWord} — choose payment method below.";
        }

        private void cmbPaymentMethod_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (panelCardInputs == null) return;
            int idx = cmbPaymentMethod.SelectedIndex;

            panelCashNote.Visibility = idx == 0 ? Visibility.Visible : Visibility.Collapsed;
            panelCardInputs.Visibility = idx == 1 ? Visibility.Visible : Visibility.Collapsed;
            panelWalletInputs.Visibility = idx == 2 ? Visibility.Visible : Visibility.Collapsed;
            panelBankInputs.Visibility = idx == 3 ? Visibility.Visible : Visibility.Collapsed;
        }

        bool ValidatePayment(out string paymentSummary)
        {
            paymentSummary = "";
            int idx = cmbPaymentMethod.SelectedIndex;

            if (idx == 0)
            {
                paymentSummary = "Cash on Delivery";
                return true;
            }
            if (idx == 1)
            {
                string cardName = txtCardName.Text.Trim();
                string cardDigits = Regex.Replace(txtCardNumber.Text, @"\s+", "");
                string expiry = txtCardExpiry.Text.Trim();
                string cvv = txtCardCvv.Text.Trim();

                if (string.IsNullOrWhiteSpace(cardName)) { MessageBox.Show("Please enter Cardholder Name."); return false; }
                if (!Regex.IsMatch(cardDigits, @"^\d{16}$")) { MessageBox.Show("Card number must be 16 digits."); return false; }
                if (!Regex.IsMatch(expiry, @"^(0[1-9]|1[0-2])/\d{2}$")) { MessageBox.Show("Expiry must be MM/YY."); return false; }
                if (!Regex.IsMatch(cvv, @"^\d{3,4}$")) { MessageBox.Show("CVV must be 3 or 4 digits."); return false; }

                paymentSummary = $"Card ending in {cardDigits.Substring(12)} ({cardName})";
                return true;
            }
            if (idx == 2)
            {
                string phone = txtWalletPhone.Text.Trim();
                string pin = txtWalletPin.Text.Trim();

                if (!Regex.IsMatch(phone, @"^03\d{9}$")) { MessageBox.Show("Enter valid 11-digit wallet number starting with 03."); return false; }
                if (!Regex.IsMatch(pin, @"^\d{4}$")) { MessageBox.Show("Wallet PIN must be 4 digits."); return false; }

                paymentSummary = $"Mobile Wallet ({phone})";
                return true;
            }
            if (idx == 3)
            {
                string bankName = txtBankName.Text.Trim();
                string acct = txtBankAccount.Text.Trim();

                if (string.IsNullOrWhiteSpace(bankName) || acct.Length < 8)
                {
                    MessageBox.Show("Enter Bank Name and valid Account/IBAN (at least 8 chars).");
                    return false;
                }

                paymentSummary = $"Bank Transfer ({bankName} • {acct})";
                return true;
            }
            return false;
        }

        private void Filter_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (petsCardsPanel == null) return;
            string type = (cmbFilterType.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "All";
            LoadStorePets(txtCustSearch.Text.Trim(), type);
        }

        private void btnCustSearch_Click(object sender, RoutedEventArgs e)
        {
            string type = (cmbFilterType.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "All";
            LoadStorePets(txtCustSearch.Text.Trim(), type);
        }

        private void btnCheckout_Click(object sender, RoutedEventArgs e)
        {
            if (_cart.Count == 0) { MessageBox.Show("Your cart is empty."); return; }
            if (!ValidatePayment(out string paymentSummary)) return;

            try
            {
                var allPets = Database.GetAll();
                foreach (var item in _cart)
                {
                    var dbPet = allPets.FirstOrDefault(p => p.Id == item.Id);
                    if (dbPet == null) continue;

                    int qty = Math.Min(item.Stock, dbPet.Stock);
                    if (qty <= 0) continue;

                    dbPet.Stock -= qty;
                    Database.Update(dbPet);
                    Database.RecordSale(dbPet.Name, qty, dbPet.Price * qty);
                }

                decimal total = _cart.Sum(i => i.Price * i.Stock);
                string orderRef = "PAW-" + DateTime.Now.ToString("HHmmss");

                _cart.Clear();
                RefreshCart();
                LoadStorePets();

                AppendCustChat($"PAID Rs {total:N0} via {paymentSummary}. Order {orderRef} confirmed!");

                MessageBox.Show(
                    $"✅ PAYMENT APPROVED!\n\nOrder Reference: {orderRef}\nPayment Method: {paymentSummary}\nTotal Paid: Rs {total:N0}\n\nStock and Sales updated in SQL Server.",
                    "PAW PARADISE — Payment Receipt", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Checkout error: " + ex.Message);
            }
        }

        private void btnLogout_Click(object sender, RoutedEventArgs e)
        {
            var role = new RoleSelectionWindow();
            role.Show();
            this.Close();
        }

        private void btnCustAsk_Click(object sender, RoutedEventArgs e)
        {
            string q = txtCustAsk.Text.Trim().ToLowerInvariant();
            if (string.IsNullOrEmpty(q)) return;
            txtCustAsk.Clear();
            AppendCustChat("YOU: " + q);

            var pets = Database.GetAll().Where(p => p.Stock > 0).ToList();

            if (q.Contains("visit") || q.Contains("appoint") || q.Contains("book"))
                AppendCustChat("Store AI: Scroll down to 'Book a Store Visit Appointment', pick a date/time, and confirm your visit!");
            else if (q.Contains("dog"))
                AppendCustChat("Store AI: Available dogs: " + string.Join(", ", pets.Where(p => p.Type.ToLower().Contains("dog")).Select(p => $"{p.Name} (Rs {p.Price:N0})")));
            else if (q.Contains("cat"))
                AppendCustChat("Store AI: Available cats: " + string.Join(", ", pets.Where(p => p.Type.ToLower().Contains("cat")).Select(p => $"{p.Name} (Rs {p.Price:N0})")));
            else if (q.Contains("rabbit"))
                AppendCustChat("Store AI: Available rabbits: " + string.Join(", ", pets.Where(p => p.Type.ToLower().Contains("rabbit")).Select(p => $"{p.Name} (Rs {p.Price:N0})")));
            else if (q.Contains("bird"))
                AppendCustChat("Store AI: Available birds: " + string.Join(", ", pets.Where(p => p.Type.ToLower().Contains("bird")).Select(p => $"{p.Name} (Rs {p.Price:N0})")));
            else if (q.Contains("pay") || q.Contains("card") || q.Contains("jazzcash") || q.Contains("easypaisa"))
                AppendCustChat("Store AI: We accept Cash on Delivery, Credit/Debit Card, JazzCash/EasyPaisa, and Bank Transfer.");
            else if (q.Contains("cheap") || q.Contains("budget") || q.Contains("under"))
            {
                var cheap = pets.OrderBy(p => p.Price).Take(3).Select(p => $"{p.Name} (Rs {p.Price:N0})");
                AppendCustChat("Store AI: Most affordable pets: " + string.Join(", ", cheap));
            }
            else
            {
                var sample = pets.Take(3).Select(p => $"{p.Name} ({p.Type}, Rs {p.Price:N0})");
                AppendCustChat("Store AI: We have " + pets.Count + " pets in stock. Popular picks: " + string.Join(", ", sample));
            }
        }

        void AppendCustChat(string msg)
        {
            txtCustChat.AppendText(msg + Environment.NewLine);
            txtCustChat.ScrollToEnd();
        }
    }
}