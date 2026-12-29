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

        private readonly BookDAO _bookDao;
        private readonly GridPager _pager;

        public PublisherWindow(PublisherDAO publisherDao, AuthorDAO authorDao, BookDAO bookDao)
        {
            InitializeComponent();

            _publisherDao = publisherDao;
            _authorDao = authorDao;
            _bookDao = bookDao;

            _pager = new GridPager(PublisherDataGrid, () => _publisherDao.GetAllPublishers());
            PagerHost.Content = _pager.Controls;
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

                _pager.Refresh(publisher);
            }
        }

        private void Change_Click(object sender, RoutedEventArgs e)
        {
            if (PublisherDataGrid.SelectedItem is not Publisher selected)
            {
                MessageBox.Show("Please select a publisher.");
                return;
            }

            var authors = _authorDao.GetAllAuthors();

            if (!authors.Any(x => x.YearsOfExperience >= 5))
            {
                MessageBox.Show(
                    "At least one author with five years of experience is required.");
                return;
            }

            var dialog = AddEntityWindow.ForPublisher(
                _publisherDao.GetAllPublishers(), authors, selected);

            dialog.Owner = this;

            if (dialog.ShowDialog() != true)
                return;

            if (dialog.Result is Publisher publisher)
            {
                _publisherDao.UpdatePublisher(publisher);

                _pager.Refresh(selected);
            }
        }

        private void Delete_Click(object sender, RoutedEventArgs e)
        {
            if (PublisherDataGrid.SelectedItem is not Publisher selected)
            {
                MessageBox.Show("Please select a publisher.");
                return;
            }

            if (_bookDao.GetAllBooks().Any(x => x.PublisherId == selected.Id))
            {
                MessageBox.Show(
                    "Cannot delete a publisher that has associated books.",
                    "Delete publisher",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            MessageBoxResult result = MessageBox.Show(
                "Are you sure you want to delete this publisher?",
                "Delete publisher",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question,
                MessageBoxResult.No);

            if (result == MessageBoxResult.Yes)
            {
                _publisherDao.RemovePublisher(selected.Id);

                PublisherDataGrid.SelectedItem = null;
                _pager.Refresh();
            }
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}