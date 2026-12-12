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

namespace WpfClient
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();

            Width = SystemParameters.PrimaryScreenWidth * 0.75;
            Height = SystemParameters.PrimaryScreenHeight * 0.75;

            AuthorDAO authorDao = new();
            PublisherDAO publisherDao = new(authorDao);
            BookDAO bookDao = new(authorDao, publisherDao);

            BookDataGrid.ItemsSource = bookDao.GetAllBooks();
        }

        private void Search_Click(object sender, RoutedEventArgs e)
        {
            if (MainTabControl.SelectedItem is not TabItem activeTab ||
                activeTab.Content != BookDataGrid)
            {
                return;
            }

            string query = SearchTextBox.Text.Trim();

            BookDataGrid.Items.Filter = query.Length == 0
                ? null
                : item => item is Book book &&
                    (book.Title.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                     book.Isbn.Contains(query, StringComparison.OrdinalIgnoreCase));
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

        }

    }
}
