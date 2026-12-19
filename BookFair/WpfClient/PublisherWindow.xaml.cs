using System.Linq;
using System.Windows;
using Core.DAO;
using Core.Models;

namespace WpfClient
{
    public partial class PublisherWindow : Window
    {
        private readonly PublisherDAO _publisherDao;
        private readonly AuthorDAO _authorDao;

        public PublisherWindow(
            PublisherDAO publisherDao,
            AuthorDAO authorDao)
        {
            InitializeComponent();

            _publisherDao = publisherDao;
            _authorDao = authorDao;

            PublisherDataGrid.ItemsSource =
                _publisherDao.GetAllPublishers();
        }

        private void Add_Click(object sender, RoutedEventArgs e)
        {
            var authors = _authorDao.GetAllAuthors();

            if (!authors.Any(x => x.YearsOfExperience >= 5))
            {
                MessageBox.Show(
                    "At least one author with five years of experience is required.");
                return;
            }

            var dialog = AddEntityWindow.ForPublisher(
                _publisherDao.GetAllPublishers(), authors);

            dialog.Owner = this;

            if (dialog.ShowDialog() != true)
                return;

            if (dialog.Result is Publisher publisher)
            {
                _publisherDao.AddPublisher(publisher);

                PublisherDataGrid.Items.Refresh();
                PublisherDataGrid.SelectedItem = publisher;
            }
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}