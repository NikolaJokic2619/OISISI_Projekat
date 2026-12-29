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

        private readonly Dictionary<DataGrid, GridPager> _pagers = new();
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

            _pagers[BookDataGrid] = new GridPager(BookDataGrid, () => _bookDao.GetAllBooks());
            _pagers[AuthorDataGrid] = new GridPager(AuthorDataGrid, () => _authorDao.GetAllAuthors());
            _pagers[VisitorDataGrid] = new GridPager(VisitorDataGrid, () => _visitorDao.GetAllVisitors());
            PagerHost.Content = _pagers[VisitorDataGrid].Controls;

            CommandBindings.Add(new CommandBinding(AddEntityCommand, AddEntity_Executed));
            CommandBindings.Add(new CommandBinding(EditEntityCommand, Edit_Click, EditEntity_CanExecute));
            CommandBindings.Add(new CommandBinding(DeleteEntityCommand, Delete_Click, EditEntity_CanExecute));

            VisitorDataGrid.SelectionChanged += (_, _) => CommandManager.InvalidateRequerySuggested();

            AuthorDataGrid.SelectionChanged += (_, _) => CommandManager.InvalidateRequerySuggested();

            BookDataGrid.SelectionChanged += (_, _) => CommandManager.InvalidateRequerySuggested();

            MainTabControl.SelectionChanged += MainTabControl_SelectionChanged;

            _statusTimer.Tick += (_, _) => UpdateStatusClock();
            Closed += (_, _) => _statusTimer.Stop();

            UpdateStatusClock();
            _statusTimer.Start();
        }

        private void Delete_Click(object sender, RoutedEventArgs e)
        {
            DataGrid grid = MainTabControl.SelectedIndex switch
            {
                0 => VisitorDataGrid,
                1 => AuthorDataGrid,
                2 => BookDataGrid,
                _ => null
            };

            if (grid == null || grid.SelectedItem == null)
            {
                MessageBox.Show("Select a row first.");
                return;
            }

            var result = MessageBox.Show(
                "Delete the selected record and its associated purchases and wishlist entries, where applicable?",
                "Delete record",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes)
                return;

            switch (grid.SelectedItem)
            {
                case Visitor visitor:

                    var visitorPurchases = _shoppingDao.GetAllShopings()
                        .Where(x => x.VisitorId == visitor.Id)
                        .ToList();

                    foreach (var purchase in visitorPurchases)
                    {
                        _shoppingDao.RemoveShoping(purchase.Id);
                    }

                    _visitorDao.RemoveVisitor(visitor.Id);
                    break;

                case Author author:

                    if (_publisherDao.GetAllPublishers()
                        .Any(x => x.ChiefAuthorId == author.Id))
                    {
                        MessageBox.Show("Author is a chief publisher.");
                        return;
                    }

                    var authorBooks = _bookDao.GetAllBooks()
                        .Where(x => x.AuthorID.Contains(author.Id))
                        .ToList();

                    if (authorBooks.Any(x =>
                        x.AuthorID.Distinct().Count() == 1))
                    {
                        MessageBox.Show("Author is the only author of a book.");
                        return;
                    }

                    foreach (Book relatedBook in authorBooks)
                    {
                        relatedBook.AuthorID.RemoveAll(
                            id => id == author.Id);

                        _bookDao.UpdateBook(relatedBook);
                    }

                    _authorDao.RemoveAuthor(author.Id);
                    break;

                case Book book:

                    var bookPurchases = _shoppingDao.GetAllShopings()
                        .Where(x => x.BookId == book.Id)
                        .ToList();

                    foreach (var purchase in bookPurchases)
                    {
                        _shoppingDao.RemoveShoping(purchase.Id);
                    }

                    foreach (Visitor v in _visitorDao.GetAllVisitors())
                    {
                        v.WishListBookIds = v.WishListBookIds
                            .Where(id => id != book.Id)
                            .ToList();

                        v.WishList.Remove(book);
                    }

                    _visitorDao.Save();
                    _bookDao.RemoveBook(book.Id);

                    break;
            }

            _pagers[grid].Refresh();
            if (grid == BookDataGrid)
                _pagers[VisitorDataGrid].Refresh();
        }

        private void EditEntity_CanExecute(object sender, CanExecuteRoutedEventArgs e)
        {
            e.CanExecute = MainTabControl.SelectedIndex switch
            {
                0 => VisitorDataGrid.SelectedItem != null,
                1 => AuthorDataGrid.SelectedItem != null,
                2 => BookDataGrid.SelectedItem != null,
                _ => false
            };
        }

        private void CancelPurchase(Visitor visitor, Shoping purchase)
        {
            Book book = purchase.Book;

            _shoppingDao.RemoveShoping(purchase.Id);

            if (!visitor.WishListBookIds.Contains(book.Id))
                visitor.WishListBookIds.Add(book.Id);

            if (!visitor.WishList.Any(b => b.Id == book.Id))
                visitor.WishList.Add(book);

            if (!book.WishlistedBy.Any(v => v.Id == visitor.Id))
                book.WishlistedBy.Add(visitor);

            _visitorDao.Save();

            _pagers[VisitorDataGrid].Refresh(visitor);
        }

        private void Edit_Click(object sender, RoutedEventArgs e)
        {
            DataGrid grid = MainTabControl.SelectedIndex switch
            {
                0 => VisitorDataGrid,
                1 => AuthorDataGrid,
                2 => BookDataGrid,
                _ => null
            };

            if (grid == null || grid.SelectedItem == null)
            {
                MessageBox.Show("Select a row first.");
                return;
            }

            switch (grid.SelectedItem)
            {
                case Visitor visitor:
                    var dialog = AddEntityWindow.ForVisitor(_visitorDao.GetAllVisitors(), visitor, purchase => CancelPurchase(visitor, purchase));

                    dialog.AllBooks = _bookDao.GetAllBooks();

                    dialog.WishlistChanged = () =>
                    {
                        _visitorDao.Save();
                    };

                    dialog.PurchaseBook = purchase =>
                    {
                        purchase.Visitor = visitor;
                        purchase.VisitorId = visitor.Id;

                        _shoppingDao.AddShoping(purchase);

                        visitor.WishListBookIds.Remove(purchase.BookId);

                        visitor.WishList.RemoveAll(b => b.Id == purchase.BookId);

                        purchase.Book.WishlistedBy.RemoveAll(v => v.Id == visitor.Id);

                        _visitorDao.Save();

                        _pagers[VisitorDataGrid].Refresh(visitor);
                    };

                    dialog.Owner = this;
                    if (dialog.ShowDialog() != true)
                        return;

                    if (dialog.Result is not Visitor updatedVisitor)
                        return;

                    updatedVisitor.Id = visitor.Id;
                    updatedVisitor.AddressId = visitor.AddressId;
                    updatedVisitor.AverageRating = visitor.AverageRating;

                    updatedVisitor.ListOfBoughtBooks = visitor.ListOfBoughtBooks;
                    updatedVisitor.WishList = visitor.WishList;
                    updatedVisitor.WishListBookIds = visitor.WishListBookIds;

                    updatedVisitor.Address.Id = visitor.AddressId;

                    if (_addressDao.GetAddressById(visitor.AddressId) != null)
                    {
                        updatedVisitor.Address = _addressDao.UpdateAddress(updatedVisitor.Address);
                    }
                    else
                    {
                        updatedVisitor.Address = _addressDao.AddAddress(updatedVisitor.Address);
                        updatedVisitor.AddressId = updatedVisitor.Address.Id;
                    }

                    _visitorDao.UpdateVisitor(updatedVisitor);

                    _pagers[grid].Refresh(visitor);
                    break;

                case Author author:
                    var authorDialog = AddEntityWindow.ForAuthor(
                        _authorDao.GetAllAuthors(), author);

                    authorDialog.AllBooks = _bookDao.GetAllBooks();

                    authorDialog.AddBookToAuthor =
                        book => _bookDao.AddAuthorToBook(book.Id, author.Id);

                    authorDialog.RemoveBookFromAuthor =
                        book => _bookDao.RemoveAuthorFromBook(book.Id, author.Id);

                    authorDialog.Owner = this;

                    if (authorDialog.ShowDialog() != true)
                        return;

                    if (authorDialog.Result is not Author updatedAuthor)
                        return;

                    updatedAuthor.Address.Id = author.AddressId;

                    if (_addressDao.GetAddressById(author.AddressId) != null)
                    {
                        author.Address =
                            _addressDao.UpdateAddress(updatedAuthor.Address);
                    }
                    else
                    {
                        author.Address =
                            _addressDao.AddAddress(updatedAuthor.Address);

                        author.AddressId = author.Address.Id;
                    }

                    author.Name = updatedAuthor.Name;
                    author.Surname = updatedAuthor.Surname;
                    author.DateOfBirth = updatedAuthor.DateOfBirth;
                    author.TelephoneNumber = updatedAuthor.TelephoneNumber;
                    author.Email = updatedAuthor.Email;
                    author.IdentityCardNumber = updatedAuthor.IdentityCardNumber;
                    author.YearsOfExperience = updatedAuthor.YearsOfExperience;

                    _authorDao.Save();

                    _pagers[grid].Refresh(author);
                    break;

                case Book book:
                    var bookDialog = AddEntityWindow.ForBook(_bookDao.GetAllBooks(), _authorDao.GetAllAuthors(), _publisherDao.GetAllPublishers(), book);

                    bookDialog.Owner = this;
                    if (bookDialog.ShowDialog() != true)
                        return;

                    if (bookDialog.Result is not Book updatedBook)
                        return;

                    updatedBook.Id = book.Id;

                    updatedBook.PurchasedBy = book.PurchasedBy;
                    updatedBook.WishlistedBy = book.WishlistedBy;

                    _bookDao.UpdateBook(updatedBook);

                    _pagers[grid].Refresh(book);
                    break;

                default:
                    MessageBox.Show("Unknown entity type.");
                    break;
            }
        }

        private void AddEntity_Executed(object sender, ExecutedRoutedEventArgs e)
        {
            if (MainTabControl.SelectedContent is not DataGrid grid)
                return;

            AddEntityWindow dialog;
            if (grid == VisitorDataGrid)
            {
                dialog = AddEntityWindow.ForVisitor(_visitorDao.GetAllVisitors());
            }
            else if (grid == AuthorDataGrid)
            {
                dialog = AddEntityWindow.ForAuthor(_authorDao.GetAllAuthors());
            }
            else
            {
                var authors = _authorDao.GetAllAuthors();
                var publishers = _publisherDao.GetAllPublishers();
                if (authors.Count == 0 || publishers.Count == 0)
                {
                    MessageBox.Show(this, "A book needs at least one registered author and a publisher.", "Add book");
                    return;
                }

                dialog = AddEntityWindow.ForBook(_bookDao.GetAllBooks(), authors, publishers);
            }

            dialog.Owner = this;
            if (dialog.ShowDialog() != true)
                return;

            object added = dialog.Result;
            try
            {
                switch (added)
                {
                    case Visitor visitor:
                        AddWithAddress(visitor.Address,
                            id => { visitor.AddressId = id; _visitorDao.AddVisitor(visitor); },
                            () => _visitorDao.GetAllVisitors().Remove(visitor));
                        break;
                    case Author author:
                        AddWithAddress(author.Address,
                            id => { author.AddressId = id; _authorDao.AddAuthor(author); },
                            () => _authorDao.GetAllAuthors().Remove(author));
                        break;
                    case Book book:
                        try
                        {
                            _bookDao.AddBook(book);
                        }
                        catch (Exception ex) when (ex is System.IO.IOException or UnauthorizedAccessException)
                        {
                            _bookDao.GetAllBooks().Remove(book);
                            throw;
                        }
                        break;
                }
            }
            catch (Exception ex) when (ex is System.IO.IOException or UnauthorizedAccessException)
            {
                MessageBox.Show(this, "The record could not be saved.\n" + ex.Message,
                    "Add record", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            _pagers[grid].Refresh(added);
            if (!grid.Items.Contains(added))
            {
                _appliedSearchQueries.Remove(grid);
                SearchTextBox.Clear();
                _pagers[grid].Search(null, added);
            }
        }

        private void AddWithAddress(Address address, Action<int> savePerson, Action removeUnsavedPerson)
        {
            bool addressSaved = false;
            try
            {
                _addressDao.AddAddress(address);
                addressSaved = true;
                savePerson(address.Id);
            }
            catch (Exception ex) when (ex is System.IO.IOException or UnauthorizedAccessException)
            {
                removeUnsavedPerson();
                _addressDao.GetAllAddresses().Remove(address);
                if (addressSaved)
                {
                    try
                    {
                        _addressDao.Save();
                    }
                    catch (Exception rollbackError) when (rollbackError is System.IO.IOException or UnauthorizedAccessException)
                    {
                        _addressDao.GetAllAddresses().Add(address);
                        throw new System.IO.IOException(
                            "The person was not added and the saved address could not be removed.", rollbackError);
                    }
                }
                throw;
            }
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
                _pagers[grid].Search(null);
                _appliedSearchQueries.Remove(grid);
                return;
            }

            if (grid == BookDataGrid)
            {
                _pagers[grid].Search(item => item is Book book &&
                    (ContainsText(book.Title, query) || ContainsText(book.Isbn, query)));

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

            _pagers[grid].Search(item => item switch
            {
                Author author => MatchesName(author.Surname, author.Name, terms),

                Visitor visitor when terms.Length == 3 =>
                    ContainsText(visitor.NumberOfMembershipCard, terms[0]) &&
                    ContainsText(visitor.Name, terms[1]) &&
                    ContainsText(visitor.Surname, terms[2]),

                Visitor visitor => MatchesName(visitor.Surname, visitor.Name, terms),

                _ => false
            });

            _appliedSearchQueries[grid] = query;
        }

        private void MainTabControl_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!ReferenceEquals(e.Source, MainTabControl))
            {
                return;
            }

            if (MainTabControl.SelectedContent is DataGrid grid)
            {
                PagerHost.Content = _pagers[grid].Controls;
                SearchTextBox.Text = _appliedSearchQueries.TryGetValue(grid, out string query)
                    ? query
                    : string.Empty;
            }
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
            PublisherWindow publisherWindow =
                new PublisherWindow(_publisherDao, _authorDao, _bookDao);

            publisherWindow.Owner = this;

            publisherWindow.ShowDialog();

            _pagers[BookDataGrid].Refresh();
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
