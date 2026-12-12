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
        private readonly AddressDAO _addressDao;
        private readonly AuthorDAO _authorDao;
        private readonly BookDAO _bookDao;
        private readonly VisitorDAO _visitorDao;
        private readonly PublisherDAO _publisherDao;
        private readonly ShopingDAO _shoppingDao;
        public MainWindow()
        {
            InitializeComponent();

            Width = SystemParameters.PrimaryScreenWidth * 0.75;
            Height = SystemParameters.PrimaryScreenHeight * 0.75;

            _addressDao = new AddressDAO();
            _authorDao = new AuthorDAO();
            _bookDao = new BookDAO();

            _visitorDao = new VisitorDAO(_bookDao);
            _publisherDao = new PublisherDAO(_authorDao);
            _shoppingDao = new ShopingDAO(_visitorDao, _bookDao);

            ConnectEntities();
        }

        private void ConnectEntities()
        {
            foreach (Book book in _bookDao.GetAllBooks())
            {
                foreach (int authorId in book.AuthorID)
                {
                    Author? author = _authorDao.GetAuthorById(authorId);

                    if (author != null)
                    {
                        book.Authors.Add(author);
                        author.Books.Add(book);
                    }
                }
            }

            foreach (Visitor visitor in _visitorDao.GetAllVisitors())
            {
                Address? address =
                    _addressDao.GetAddressById(visitor.AddressId);

                if (address != null)
                {
                    visitor.Address = address;
                }
            }

            foreach (Author author in _authorDao.GetAllAuthors())
            {
                Address? address =
                    _addressDao.GetAddressById(author.AddressId);

                if (address != null)
                {
                    author.Address = address;
                }
            }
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
