using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using Core.DAO;
using Core.Models;
using System.Windows.Threading;

namespace WpfClient
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        public static readonly RoutedUICommand AddEntityCommand =
    new("Add", nameof(AddEntityCommand), typeof(MainWindow));

        public static readonly RoutedUICommand EditEntityCommand =
            new("Edit", nameof(EditEntityCommand), typeof(MainWindow));

        public static readonly RoutedUICommand DeleteEntityCommand =
            new("Delete", nameof(DeleteEntityCommand), typeof(MainWindow));

        private readonly AddressDAO _addressDao;
        private readonly AuthorDAO _authorDao;
        private readonly PublisherDAO _publisherDao;
        private readonly BookDAO _bookDao;
        private readonly VisitorDAO _visitorDao;
        private readonly ShopingDAO _shoppingDao;

        private readonly Dictionary<DataGrid, string> _appliedSearchQueries = new();

        private readonly DispatcherTimer _statusTimer = new()
        {
            Interval = TimeSpan.FromSeconds(1)
        };

        public MainWindow()
        {
            InitializeComponent();

            Width = SystemParameters.PrimaryScreenWidth * 0.75;
            Height = SystemParameters.PrimaryScreenHeight * 0.75;

            _addressDao = new AddressDAO();
            _authorDao = new AuthorDAO();
            _publisherDao = new PublisherDAO(_authorDao);
            _bookDao = new BookDAO(_authorDao, _publisherDao);
            _visitorDao = new VisitorDAO(_bookDao);
            _shoppingDao = new ShopingDAO(_visitorDao, _bookDao);

            foreach (Visitor visitor in _visitorDao.GetAllVisitors())
            {
                var address = _addressDao.GetAddressById(visitor.AddressId);
                if (address is not null)
                {
                    visitor.Address = address;
                }
            }

            foreach (Author author in _authorDao.GetAllAuthors())
            {
                var address = _addressDao.GetAddressById(author.AddressId);
                if (address is not null)
                {
                    author.Address = address;
                }
            }

            BookDataGrid.ItemsSource = _bookDao.GetAllBooks();
            AuthorDataGrid.ItemsSource = _authorDao.GetAllAuthors();
            VisitorDataGrid.ItemsSource = _visitorDao.GetAllVisitors();

            MainTabControl.SelectionChanged += MainTabControl_SelectionChanged;

            _statusTimer.Tick += (_, _) => UpdateStatusClock();
            Closed += (_, _) => _statusTimer.Stop();

            UpdateStatusClock();
            _statusTimer.Start();
        }

        private void UpdateStatusClock()
        {
            StatusClockText.Text = DateTime.Now.ToString("HH:mm:ss dd.MM.yyyy.");
        }

        private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control)
            {
                SearchTextBox.Focus();
                SearchTextBox.SelectAll();
                e.Handled = true;
                return;
            }

            if (e.Key == Key.Enter && Keyboard.Modifiers == ModifierKeys.None &&
                SearchTextBox.IsKeyboardFocusWithin)
            {
                Search_Click(sender, e);
                e.Handled = true;
            }
        }

        private void Search_Click(object sender, RoutedEventArgs e)
        {
            if (MainTabControl.SelectedContent is not DataGrid grid)
            {
                return;
            }

            string query = SearchTextBox.Text.Trim();

            if (query.Length == 0)
            {
                grid.Items.Filter = null;
                _appliedSearchQueries.Remove(grid);
                return;
            }

            if (grid == BookDataGrid)
            {
                grid.Items.Filter = item => item is Book book &&
                    (ContainsText(book.Title, query) || ContainsText(book.Isbn, query));

                _appliedSearchQueries[grid] = query;
                return;
            }

            string[] terms = query.Split(',', StringSplitOptions.TrimEntries);
            int maxTerms = grid == VisitorDataGrid ? 3 : 2;

            if (terms.Length > maxTerms || terms.Any(string.IsNullOrEmpty))
            {
                MessageBox.Show(this, "Enter a valid comma-separated search query.", "Search");
                return;
            }

            grid.Items.Filter = item => item switch
            {
                Author author => MatchesName(author.Surname, author.Name, terms),

                Visitor visitor when terms.Length == 3 =>
                    ContainsText(visitor.NumberOfMembershipCard, terms[0]) &&
                    ContainsText(visitor.Name, terms[1]) &&
                    ContainsText(visitor.Surname, terms[2]),

                Visitor visitor => MatchesName(visitor.Surname, visitor.Name, terms),

                _ => false
            };

            _appliedSearchQueries[grid] = query;
        }

        private void MainTabControl_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!ReferenceEquals(e.Source, MainTabControl))
            {
                return;
            }

            SearchTextBox.Text =
                MainTabControl.SelectedContent is DataGrid grid &&
                _appliedSearchQueries.TryGetValue(grid, out string query)
                    ? query
                    : string.Empty;
        }

        private static bool MatchesName(string surname, string name, string[] terms)
        {
            return ContainsText(surname, terms[0]) &&
                (terms.Length == 1 || ContainsText(name, terms[1]));
        }

        private static bool ContainsText(string value, string query)
        {
            return value?.Contains(query, StringComparison.OrdinalIgnoreCase) == true;
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
        private void OpenVisitors_Click(object sender, RoutedEventArgs e)
        {
            MainTabControl.SelectedIndex = 0;
        }

        private void OpenAuthors_Click(object sender, RoutedEventArgs e)
        {
            MainTabControl.SelectedIndex = 1;
        }

        private void OpenBooks_Click(object sender, RoutedEventArgs e)
        {
            MainTabControl.SelectedIndex = 2;
        }
        private void About_Click(object sender, RoutedEventArgs e)
        {
            AboutWindow aboutWindow = new AboutWindow();

            aboutWindow.Owner = this;

            aboutWindow.ShowDialog();
        }
        private void OpenPublishers_Click(object sender, RoutedEventArgs e)
        {
            PublisherWindow publisherWindow = new PublisherWindow();

            publisherWindow.Owner = this;

            publisherWindow.ShowDialog();
        }
        private void Save_Click(object sender, RoutedEventArgs e)
        {
            _addressDao.Save();
            _authorDao.Save();
            _bookDao.Save();
            _visitorDao.Save();
            _publisherDao.Save();
            _shoppingDao.Save();

            MessageBox.Show("Data was saved successfully.");
        }

    }
}
