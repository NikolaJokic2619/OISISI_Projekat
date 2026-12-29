
#nullable enable

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Mail;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Controls.Primitives;
using Core.Models;

namespace WpfClient;

internal sealed class AddEntityWindow : Window
{
    private readonly StackPanel _fields = new() { Margin = new Thickness(18, 12, 18, 12) };
    private readonly Button _confirm = new() { Content = "Confirm", IsDefault = true, MinWidth = 85, Margin = new Thickness(8, 0, 0, 0) };
    private readonly List<Func<bool>> _rules = new();
    private readonly Dictionary<string, TabItem> _extraTabs = new();
    private static readonly string[] BirthDateFormats = { "d'.'M'.'yyyy", "d'.'M'.'yyyy'.'", "d'/'M'/'yyyy" };
    public object? Result { get; private set; }

    public IReadOnlyList<Book> AllBooks { get; set; } = Array.Empty<Book>();

    public Func<Book, bool>? AddBookToAuthor { get; set; }

    public Func<Book, bool>? RemoveBookFromAuthor { get; set; }

    public Action? WishlistChanged { get; set; }

    public Action<Shoping>? PurchaseBook { get; set; }
    private Action? _refreshPurchased;
    public static AddEntityWindow ForPublisher(IReadOnlyList<Publisher> existing, IReadOnlyList<Author> authors, Publisher? selected = null)
    {
        var form = new AddEntityWindow(
            selected == null ? "Add publisher" : "Edit publisher");

        var code = form.TextField("Publisher code", selected?.Password ?? "");
        var name = form.TextField("Publisher name", selected?.NameOfThePublisher ?? "");

        form.Require(() => !existing.Any(x =>
            (selected == null || x.Id != selected.Id) &&
            SameCode(x.Password, code.Text)));

        var chief = form.ChoiceField(
            "Chief author",
            authors.Where(x => x.YearsOfExperience >= 5)
                .Select(x => new Choice<Author>(
                    $"{x.Name} {x.Surname}", x))
                .ToArray());

        if (selected != null)
        {
            chief.SelectedItem = chief.Items
                .Cast<Choice<Author>>()
                .FirstOrDefault(x => x.Value.Id == selected.ChiefAuthorId);
        }

        return form.Complete(() => new Publisher
        {
            Id = selected?.Id ?? 0,
            Password = code.Text.Trim(),
            NameOfThePublisher = name.Text.Trim(),
            ChiefAuthorId =
                ((Choice<Author>)chief.SelectedItem).Value.Id
        });
    }

    private AddEntityWindow(string title, params string[] extraTabs)
    {
        Title = title;
        Width = 455;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ShowInTaskbar = false;

        var cancel = new Button { Content = "Cancel", IsCancel = true, MinWidth = 85 };
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        buttons.Children.Add(cancel);
        buttons.Children.Add(_confirm);

        var footer = new StackPanel { Margin = new Thickness(18, 0, 18, 16) };
        footer.Children.Add(buttons);

        var content = new DockPanel();
        DockPanel.SetDock(footer, Dock.Bottom);
        content.Children.Add(footer);
        var scrollViewer = new ScrollViewer
        {
            MaxHeight = Math.Min(570, SystemParameters.WorkArea.Height * 0.62),
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Content = _fields
        };

        if (extraTabs.Length > 0)
        {
            var tabs = new TabControl
            {
                MinHeight = 350
            };

            tabs.Items.Add(new TabItem
            {
                Header = "Information",
                Content = scrollViewer
            });

            foreach (string tabName in extraTabs)
            {
                var tab = new TabItem
                {
                    Header = tabName,
                    Content = new Grid()
                };

                _extraTabs[tabName] = tab;
                tabs.Items.Add(tab);
            }

            tabs.SelectedIndex = 0;
            content.Children.Add(tabs);
        }
        else
        {
            content.Children.Add(scrollViewer);
        }
        Content = content;
    }

    private bool ConfirmCancellation(Book book)
    {
        var dialog = new Window
        {
            Title = "Cancel purchase",
            Owner = this,
            Width = 350,
            Height = 160,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            ResizeMode = ResizeMode.NoResize,
            ShowInTaskbar = false
        };

        var panel = new StackPanel
        {
            Margin = new Thickness(15)
        };

        var message = new TextBlock
        {
            Text = $"Are you sure you want to cancel the purchase of \"{book.Title}\"?",
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 20)
        };

        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right
        };

        var confirm = new Button
        {
            Content = "Confirm",
            Width = 85,
            Margin = new Thickness(0, 0, 10, 0)
        };

        var cancel = new Button
        {
            Content = "Cancel",
            Width = 85,
            IsCancel = true
        };

        confirm.Click += (_, _) => dialog.DialogResult = true;

        buttons.Children.Add(confirm);
        buttons.Children.Add(cancel);

        panel.Children.Add(message);
        panel.Children.Add(buttons);

        dialog.Content = panel;

        return dialog.ShowDialog() == true;
    }

    private Grid CreatePurchasedTab(Visitor visitor, Action<Shoping>? cancelPurchase)
    {
        var grid = new Grid
        {
            Margin = new Thickness(10)
        };

        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var cancelPurchaseButton = new Button
        {
            Content = "Cancel purchase",
            HorizontalAlignment = HorizontalAlignment.Left,
            Margin = new Thickness(0, 0, 0, 10),
            Padding = new Thickness(10, 5, 10, 5),
            IsEnabled = false
        };

        Grid.SetRow(cancelPurchaseButton, 0);
        grid.Children.Add(cancelPurchaseButton);

        var purchasedGrid = new DataGrid
        {
            AutoGenerateColumns = false,
            IsReadOnly = true,
            CanUserAddRows = false,
            CanUserDeleteRows = false,
            SelectionMode = DataGridSelectionMode.Single,
            SelectionUnit = DataGridSelectionUnit.FullRow,
            MaxHeight = 350
        };

        purchasedGrid.SelectionChanged += (_, _) =>
        {
            cancelPurchaseButton.IsEnabled =
                cancelPurchase != null &&
                purchasedGrid.SelectedItem is Shoping;
        };

        purchasedGrid.Columns.Add(new DataGridTextColumn
        {
            Header = "ISBN",
            Binding = new Binding("Book.Isbn"),
            Width = DataGridLength.Auto
        });

        purchasedGrid.Columns.Add(new DataGridTextColumn
        {
            Header = "Title",
            Binding = new Binding("Book.Title"),
            Width = new DataGridLength(1, DataGridLengthUnitType.Star)
        });

        purchasedGrid.Columns.Add(new DataGridTextColumn
        {
            Header = "Date",
            Binding = new Binding("DateOfBuying")
            {
                StringFormat = "dd.MM.yyyy."
            },
            Width = DataGridLength.Auto
        });

        purchasedGrid.Columns.Add(new DataGridTextColumn
        {
            Header = "Rating",
            Binding = new Binding("Rating"),
            Width = DataGridLength.Auto
        });

        purchasedGrid.Columns.Add(new DataGridTextColumn
        {
            Header = "Price",
            Binding = new Binding("Book.Price")
            {
                StringFormat = "0.00"
            },
            Width = DataGridLength.Auto
        });

        Grid.SetRow(purchasedGrid, 1);
        grid.Children.Add(purchasedGrid);

     
        var statistics = new StackPanel
        {
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 10, 0, 0)
        };

        double averageRating = visitor.ListOfBoughtBooks.Count == 0
            ? 0
            : visitor.ListOfBoughtBooks.Average(x => x.Rating);

        decimal totalSpent = visitor.ListOfBoughtBooks
            .Sum(x => x.Book.Price);

        var averageText = new TextBlock
        {
            Text = $"Average rating: {averageRating:F2}",
            Margin = new Thickness(0, 0, 0, 5)
        };

        var totalText = new TextBlock
        {
            Text = $"Total spent: {totalSpent:F2} RSD"
        };

        statistics.Children.Add(averageText);
        statistics.Children.Add(totalText);

        var purchasedPager = new GridPager(purchasedGrid, () => visitor.ListOfBoughtBooks);
        Grid.SetRow(purchasedPager.Controls, 2);
        grid.Children.Add(purchasedPager.Controls);
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        Grid.SetRow(statistics, 3);
        grid.Children.Add(statistics);

        _refreshPurchased = () =>
        {
            purchasedPager.Refresh();

            averageRating = visitor.ListOfBoughtBooks.Count == 0 ? 0 : visitor.ListOfBoughtBooks.Average(x => x.Rating);

            totalSpent = visitor.ListOfBoughtBooks.Sum(x => x.Book.Price);

            averageText.Text = $"Average rating: {averageRating:F2}";
            totalText.Text = $"Total spent: {totalSpent:F2} RSD";
        };

        cancelPurchaseButton.Click += (_, _) =>
        {
            if (purchasedGrid.SelectedItem is not Shoping selectedPurchase)
                return;

            if (cancelPurchase == null)
                return;

            if (!ConfirmCancellation(selectedPurchase.Book))
                return;

            cancelPurchase(selectedPurchase);

            purchasedGrid.SelectedItem = null;

            _refreshPurchased?.Invoke();

            cancelPurchaseButton.IsEnabled = false;
        };

        return grid;
    }

    private Book? ShowAddWishlistDialog(Visitor visitor, IReadOnlyList<Book> books)
    {
        var availableBooks = books
            .Where(book =>
                !visitor.WishList.Any(b => b.Id == book.Id) &&
                !visitor.ListOfBoughtBooks.Any(p => p.BookId == book.Id))
            .ToList();

        return ShowBookPicker(availableBooks, "Add");
    }

    private Book? ShowBookPicker(
        IReadOnlyList<Book> availableBooks,
        string buttonText)
    {
        if (availableBooks.Count == 0)
        {
            MessageBox.Show(
                this,
                "There are no available books.",
                "Add book");

            return null;
        }

        var dialog = new Window
        {
            Title = "Add book",
            Owner = this,
            Width = 400,
            Height = 320,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            ResizeMode = ResizeMode.NoResize,
            ShowInTaskbar = false
        };

        var grid = new Grid
        {
            Margin = new Thickness(15)
        };

        grid.RowDefinitions.Add(new RowDefinition
        {
            Height = new GridLength(1, GridUnitType.Star)
        });

        grid.RowDefinitions.Add(new RowDefinition
        {
            Height = GridLength.Auto
        });

        var bookList = new ListBox
        {
            ItemsSource = availableBooks.Select(book => new Choice<Book>($"{book.Isbn} {book.Title}", book)).ToList(),
            SelectionMode = SelectionMode.Single
        };

        Grid.SetRow(bookList, 0);
        grid.Children.Add(bookList);

        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 10, 0, 0)
        };

        var cancelButton = new Button
        {
            Content = "Cancel",
            MinWidth = 80,
            IsCancel = true,
            Margin = new Thickness(0, 0, 10, 0)
        };

        var addButton = new Button
        {
            Content = buttonText,
            MinWidth = 80,
            IsEnabled = false
        };

        bookList.SelectionChanged += (_, _) =>
        {
            addButton.IsEnabled = bookList.SelectedItem != null;
        };

        addButton.Click += (_, _) =>
        {
            dialog.DialogResult = true;
        };

        buttons.Children.Add(cancelButton);
        buttons.Children.Add(addButton);

        Grid.SetRow(buttons, 1);
        grid.Children.Add(buttons);

        dialog.Content = grid;

        if (dialog.ShowDialog() == true && bookList.SelectedItem is Choice<Book> selected)
        {
            return selected.Value;
        }

        return null;
    }

    private bool ConfirmWishlistRemoval(Book book)
    {
        var dialog = new Window
        {
            Title = "Remove book",
            Owner = this,
            Width = 380,
            SizeToContent = SizeToContent.Height,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            ResizeMode = ResizeMode.NoResize,
            ShowInTaskbar = false
        };

        var panel = new StackPanel
        {
            Margin = new Thickness(15)
        };

        var message = new TextBlock
        {
            Text = $"Are you sure you want to remove \"{book.Title}\" from the wishlist?",
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 20)
        };

        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right
        };

        var confirm = new Button
        {
            Content = "Confirm",
            MinWidth = 85,
            Margin = new Thickness(0, 0, 10, 0)
        };

        var cancel = new Button
        {
            Content = "Cancel",
            MinWidth = 85,
            IsCancel = true
        };

        confirm.Click += (_, _) =>
        {
            dialog.DialogResult = true;
        };

        buttons.Children.Add(confirm);
        buttons.Children.Add(cancel);

        panel.Children.Add(message);
        panel.Children.Add(buttons);

        dialog.Content = panel;

        return dialog.ShowDialog() == true;
    }

    private static AddEntityWindow ForPurchase(Book book)
    {
        var form = new AddEntityWindow("Purchase book");

        var isbn = form.TextField("ISBN", book.Isbn);
        isbn.IsReadOnly = true;

        var title = form.TextField("Title", book.Title);
        title.IsReadOnly = true;

        var rating = form.IntegerField("Rating", 1, 5);

        var purchaseDate = new DatePicker
        {
            SelectedDateFormat = DatePickerFormat.Short
        };

        form.AddField("Purchase date", purchaseDate);

        form.Require(() => purchaseDate.SelectedDate.HasValue);

        purchaseDate.SelectedDateChanged += (_, _) =>
        {
            form.RefreshValidation();
        };

        return form.Complete(() => new Shoping
        {
            Book = book,
            BookId = book.Id,
            Rating = int.Parse(rating.Text),
            DateOfBuying = DateOnly.FromDateTime(
                purchaseDate.SelectedDate!.Value),
            Comment = ""
        });
    }

    private Grid CreateWishlistTab(Visitor visitor)
    {
        var grid = new Grid
        {
            Margin = new Thickness(10)
        };

        grid.RowDefinitions.Add(new RowDefinition
        {
            Height = GridLength.Auto
        });

        grid.RowDefinitions.Add(new RowDefinition
        {
            Height = new GridLength(1, GridUnitType.Star)
        });

        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Margin = new Thickness(0, 0, 0, 10)
        };

        var addButton = new Button
        {
            Content = "Add",
            MinWidth = 80,
            Padding = new Thickness(10, 5, 10, 5),
            Margin = new Thickness(0, 0, 10, 0)
        };

        var deleteButton = new Button
        {
            Content = "Delete",
            MinWidth = 80,
            Padding = new Thickness(10, 5, 10, 5),
            Margin = new Thickness(0, 0, 10, 0),
            IsEnabled = false
        };

        var purchaseButton = new Button
        {
            Content = "Purchase",
            MinWidth = 80,
            Padding = new Thickness(10, 5, 10, 5),
            IsEnabled = false
        };

        buttons.Children.Add(addButton);
        buttons.Children.Add(deleteButton);
        buttons.Children.Add(purchaseButton);

        Grid.SetRow(buttons, 0);
        grid.Children.Add(buttons);

        var wishlistGrid = new DataGrid
        {
            AutoGenerateColumns = false,
            IsReadOnly = true,
            CanUserAddRows = false,
            CanUserDeleteRows = false,
            SelectionMode = DataGridSelectionMode.Single,
            SelectionUnit = DataGridSelectionUnit.FullRow,
            SelectedValuePath = "Book",
            MaxHeight = 350
        };

        wishlistGrid.Columns.Add(new DataGridTextColumn
        {
            Header = "ISBN",
            Binding = new Binding("Isbn"),
            Width = DataGridLength.Auto
        });

        wishlistGrid.Columns.Add(new DataGridTextColumn
        {
            Header = "Title",
            Binding = new Binding("Title"),
            Width = new DataGridLength(1, DataGridLengthUnitType.Star)
        });

        wishlistGrid.Columns.Add(new DataGridTextColumn
        {
            Header = "Author",
            Binding = new Binding("Authors"),
            Width = new DataGridLength(1, DataGridLengthUnitType.Star)
        });

        wishlistGrid.Columns.Add(new DataGridTextColumn
        {
            Header = "Publisher",
            Binding = new Binding("Publisher"),
            Width = DataGridLength.Auto
        });

        wishlistGrid.Columns.Add(new DataGridTextColumn
        {
            Header = "Price",
            Binding = new Binding("Price")
            {
                StringFormat = "0.00"
            },
            Width = DataGridLength.Auto
        });

        var wishlistPager = new GridPager(wishlistGrid, () => visitor.WishList
                .Select(book => new
                {
                    Id = book.Id,
                    Book = book,
                    Isbn = book.Isbn,
                    Title = book.Title,
                    Authors = string.Join(", ",
                        book.Authors.Select(a => $"{a.Name} {a.Surname}")),
                    Publisher = book.Publisher?.NameOfThePublisher ?? "",
                    Price = book.Price
                })
                .ToList());

        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        Grid.SetRow(wishlistPager.Controls, 2);
        grid.Children.Add(wishlistPager.Controls);
        grid.Loaded += (_, _) => wishlistPager.Refresh();

        addButton.Click += (_, _) =>
        {
            Book? selectedBook = ShowAddWishlistDialog(visitor, AllBooks);

            if (selectedBook == null)
                return;

            if (!visitor.WishListBookIds.Contains(selectedBook.Id))
                visitor.WishListBookIds.Add(selectedBook.Id);

            if (!visitor.WishList.Any(b => b.Id == selectedBook.Id))
                visitor.WishList.Add(selectedBook);

            if (!selectedBook.WishlistedBy.Any(v => v.Id == visitor.Id))
                selectedBook.WishlistedBy.Add(visitor);

            WishlistChanged?.Invoke();

            wishlistPager.Refresh();
        };

        deleteButton.Click += (_, _) =>
        {
            if (wishlistGrid.SelectedValue is not Book selectedBook)
                return;

            if (!ConfirmWishlistRemoval(selectedBook))
                return;

            visitor.WishListBookIds.Remove(selectedBook.Id);

            visitor.WishList.RemoveAll(b => b.Id == selectedBook.Id);

            selectedBook.WishlistedBy.RemoveAll(v => v.Id == visitor.Id);

            WishlistChanged?.Invoke();

            wishlistPager.Refresh();

            deleteButton.IsEnabled = false;
            purchaseButton.IsEnabled = false;
        };

        purchaseButton.Click += (_, _) =>
        {
            if (wishlistGrid.SelectedValue is not Book selectedBook)
                return;

            if (PurchaseBook == null)
                return;

            var dialog = ForPurchase(selectedBook);

            dialog.Owner = this;

            if (dialog.ShowDialog() != true)
                return;

            if (dialog.Result is not Shoping purchase)
                return;

            PurchaseBook(purchase);

            wishlistPager.Refresh();
            _refreshPurchased?.Invoke();

            deleteButton.IsEnabled = false;
            purchaseButton.IsEnabled = false;
        };

        wishlistGrid.SelectionChanged += (_, _) =>
        {
            bool selected = wishlistGrid.SelectedItem != null;

            deleteButton.IsEnabled = selected;
            purchaseButton.IsEnabled = selected;
        };

        Grid.SetRow(wishlistGrid, 1);
        grid.Children.Add(wishlistGrid);

        return grid;
    }

    public static AddEntityWindow ForVisitor(IReadOnlyList<Visitor> existing, Visitor? selected = null, Action<Shoping>? cancelPurchase = null)
    {
        var form = new AddEntityWindow(selected == null ? "Add visitor" : "Edit visitor", selected == null ? Array.Empty<string>() : new[] { "Purchased", "Wishlist" });

        if (selected != null)
        {
            form.Width = 650;
            form._extraTabs["Purchased"].Content = form.CreatePurchasedTab(selected, cancelPurchase);
            form._extraTabs["Wishlist"].Content = form.CreateWishlistTab(selected);
        }

        var card = form.TextField(
            "Membership card",
            selected?.NumberOfMembershipCard ?? "");

        form.Require(() => !existing.Any(x =>
            (selected == null || x.Id != selected.Id) &&
            SameCode(x.NumberOfMembershipCard, card.Text)));

        var person = form.PersonFields();

        var year = form.IntegerField(
            "Membership year", 1, 9999,
            (selected?.CurrentYearOfMembership ??
             DateTime.Today.Year).ToString());
        
        var status = form.ChoiceField(
            "Status", new[] { "Redovan", "VIP" });

        status.SelectedIndex = selected?.Status == Status.B ? 1 : 0;

        if (selected != null)
        {
            person.Name.Text = selected.Name;
            person.Surname.Text = selected.Surname;

            person.Birth.Text =
                selected.DateOfBirth.ToString("dd.MM.yyyy");

            person.Phone.Text = selected.TelephoneNumber;
            person.Email.Text = selected.Email;

            person.Street.Text = selected.Address?.Street ?? "";
            person.Number.Text = selected.Address?.Number ?? "";
            person.City.Text = selected.Address?.City ?? "";
            person.Country.Text = selected.Address?.Country ?? "";
        }

        return form.Complete(() => new Visitor
        {
            NumberOfMembershipCard = card.Text.Trim(),
            Name = person.Name.Text.Trim(),
            Surname = person.Surname.Text.Trim(),

            DateOfBirth = DateOnly.ParseExact(
                person.Birth.Text.Trim(),
                BirthDateFormats,
                CultureInfo.InvariantCulture),

            TelephoneNumber = person.Phone.Text.Trim(),
            Email = person.Email.Text.Trim(),
            Address = ReadAddress(person),

            CurrentYearOfMembership = int.Parse(year.Text),

            Status = status.SelectedIndex == 0
                ? Status.P
                : Status.B
        });
    }

    private DockPanel CreateAuthorBooksTab(Author author)
    {
        var panel = new DockPanel { Margin = new Thickness(10) };

        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Margin = new Thickness(0, 0, 0, 8)
        };

        var addButton = new Button
        {
            Content = "Add book",
            MinWidth = 100
        };

        var removeButton = new Button
        {
            Content = "Remove book",
            MinWidth = 100,
            Margin = new Thickness(8, 0, 0, 0),
            IsEnabled = false
        };

        buttons.Children.Add(addButton);
        buttons.Children.Add(removeButton);

        DockPanel.SetDock(buttons, Dock.Top);
        panel.Children.Add(buttons);

        var booksGrid = new DataGrid
        {
            AutoGenerateColumns = false,
            IsReadOnly = true,
            CanUserAddRows = false,
            CanUserDeleteRows = false,
            SelectionMode = DataGridSelectionMode.Single,
            SelectionUnit = DataGridSelectionUnit.FullRow,
            MaxHeight = 350
        };

        void AddColumn(string header, string property, DataGridLength width)
        {
            booksGrid.Columns.Add(new DataGridTextColumn
            {
                Header = header,
                Binding = new Binding(property),
                Width = width
            });
        }

        AddColumn(
            "ISBN",
            nameof(Book.Isbn),
            DataGridLength.Auto);

        AddColumn(
            "Title",
            nameof(Book.Title),
            new DataGridLength(1, DataGridLengthUnitType.Star));

        AddColumn(
            "Publication year",
            nameof(Book.PublicationYear),
            DataGridLength.Auto);

        AddColumn(
            "Genre",
            nameof(Book.Genre),
            DataGridLength.Auto);

        var pager = new GridPager(booksGrid, () => author.Books);

        addButton.Click += (_, _) =>
        {
            var available = AllBooks
                .Where(b => !b.AuthorID.Contains(author.Id))
                .ToList();

            var book = ShowBookPicker(available, "Confirm");

            if (book == null)
                return;

            try
            {
                if (AddBookToAuthor?.Invoke(book) != true)
                {
                    MessageBox.Show(
                        this,
                        "Could not link this book.",
                        "Add book");

                    return;
                }
            }
            catch (Exception ex) when (
                ex is System.IO.IOException or UnauthorizedAccessException)
            {
                MessageBox.Show(
                    this,
                    "Could not save the book.\n" + ex.Message,
                    "Add book",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);

                return;
            }

            pager.Refresh(book);
        };

        booksGrid.SelectionChanged += (_, _) =>
        {
            removeButton.IsEnabled = booksGrid.SelectedItem is Book;
        };

        removeButton.Click += (_, _) =>
        {
            if (booksGrid.SelectedItem is not Book book)
                return;

            string message =
                $"Remove \"{book.Title}\" (ISBN {book.Isbn}) from " +
                $"{author.Name} {author.Surname}'s list of books?";

            if (book.AuthorID.All(id => id == author.Id))
            {
                message += "\n\nThis book will have no assigned authors.";
            }

            var result = MessageBox.Show(
                this,
                message,
                "Remove book",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question,
                MessageBoxResult.No);

            if (result != MessageBoxResult.Yes)
                return;

            try
            {
                if (RemoveBookFromAuthor?.Invoke(book) != true)
                {
                    MessageBox.Show(
                        this,
                        "Could not unlink this book.",
                        "Remove book");

                    return;
                }
            }
            catch (Exception ex) when (
                ex is System.IO.IOException or UnauthorizedAccessException)
            {
                MessageBox.Show(
                    this,
                    "Could not save the change.\n" + ex.Message,
                    "Remove book",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);

                return;
            }

            booksGrid.SelectedItem = null;

            pager.Refresh();
        };

        DockPanel.SetDock(pager.Controls, Dock.Bottom);
        panel.Children.Add(pager.Controls);

        panel.Children.Add(booksGrid);

        return panel;
    }

    public static AddEntityWindow ForAuthor(IReadOnlyList<Author> existing, Author? selected = null)
    {
        var form = new AddEntityWindow(selected == null ? "Add author" : "Edit author", selected == null ? Array.Empty<string>() : new[] { "Books" });

        var person = form.PersonFields();

        var card = form.TextField(
            "Identity card",
            selected?.IdentityCardNumber ?? "");

        form.Require(() => !existing.Any(x =>
            (selected == null || x.Id != selected.Id) &&
            SameCode(x.IdentityCardNumber, card.Text)));

        var experience = form.IntegerField(
            "Years of experience", 0,
            initial: selected?.YearsOfExperience.ToString() ?? "");

        if (selected != null)
        {
            form.Width = 650;

            form._extraTabs["Books"].Content =
                form.CreateAuthorBooksTab(selected);

            person.Name.Text = selected.Name;
            person.Surname.Text = selected.Surname;
            person.Birth.Text = selected.DateOfBirth.ToString("dd.MM.yyyy");
            person.Phone.Text = selected.TelephoneNumber;
            person.Email.Text = selected.Email;
            person.Street.Text = selected.Address?.Street ?? "";
            person.Number.Text = selected.Address?.Number ?? "";
            person.City.Text = selected.Address?.City ?? "";
            person.Country.Text = selected.Address?.Country ?? "";
        }

        return form.Complete(() => new Author
        {
            Name = person.Name.Text.Trim(),
            Surname = person.Surname.Text.Trim(),
            DateOfBirth = DateOnly.ParseExact(
                person.Birth.Text.Trim(),
                BirthDateFormats,
                CultureInfo.InvariantCulture),

            TelephoneNumber = person.Phone.Text.Trim(),
            Email = person.Email.Text.Trim(),
            Address = ReadAddress(person),
            IdentityCardNumber = card.Text.Trim(),
            YearsOfExperience = int.Parse(experience.Text)
        });
    }

    public static AddEntityWindow ForBook(IReadOnlyList<Book> existing, IReadOnlyList<Author> authors, IReadOnlyList<Publisher> publishers, Book? selected = null)
    {
        var form = new AddEntityWindow(
            selected == null ? "Add book" : "Edit book");

        var isbn = form.TextField("ISBN", selected?.Isbn ?? "");

        form.Require(() => !existing.Any(x =>
            (selected == null || x.Id != selected.Id) &&
            SameCode(x.Isbn, isbn.Text)));

        var title = form.TextField("Title", selected?.Title ?? "");
        var genre = form.TextField("Genre", selected?.Genre ?? "");

        var year = form.IntegerField(
            "Publication year", 1, 9999,
            selected?.PublicationYear.ToString() ?? "");

        var price = form.TextField(
            "Price", selected?.Price.ToString() ?? "");

        form.Require(() => TryPrice(price.Text, out _));

        var pages = form.IntegerField(
            "Page count", 1,
            initial: selected?.PageCount.ToString() ?? "");

        var publisher = form.ChoiceField(
            "Publisher",
            publishers.Select(x =>
                new Choice<Publisher>(x.NameOfThePublisher, x)).ToArray());

        var authorList = new ListBox
        {
            ItemsSource = authors.Select(x =>
                new Choice<Author>(
                    $"{x.Name} {x.Surname} ({x.IdentityCardNumber})",
                    x)).ToArray(),

            SelectionMode = SelectionMode.Multiple,
            MinHeight = 70,
            MaxHeight = 105
        };

        form.AddField("Authors (select one or more)", authorList);
        form.Require(() => authorList.SelectedItems.Count > 0);

        if (selected != null)
        {
            publisher.SelectedItem = publisher.Items
                .Cast<Choice<Publisher>>()
                .FirstOrDefault(x => x.Value.Id == selected.PublisherId);

            foreach (Choice<Author> author in authorList.Items)
            {
                if (selected.AuthorID?.Contains(author.Value.Id) == true)
                {
                    authorList.SelectedItems.Add(author);
                }
            }
        }

        return form.Complete(() =>
        {
            TryPrice(price.Text, out decimal value);

            return new Book
            {
                Isbn = isbn.Text.Trim(),
                Title = title.Text.Trim(),
                Genre = genre.Text.Trim(),
                PublicationYear = int.Parse(year.Text),
                Price = value,
                PageCount = int.Parse(pages.Text),

                PublisherId =
                    ((Choice<Publisher>)publisher.SelectedItem).Value.Id,

                AuthorID = authorList.SelectedItems
                    .Cast<Choice<Author>>()
                    .Select(x => x.Value.Id)
                    .ToList()
            };
        });
    }

    private PersonInputs PersonFields()
    {
        var name = TextField("First name");
        var surname = TextField("Last name");
        var birth = TextField("Date of birth (DD.MM.YYYY)");
        Require(() =>
            DateOnly.TryParseExact(birth.Text.Trim(), BirthDateFormats, CultureInfo.InvariantCulture,
                DateTimeStyles.None, out DateOnly date) &&
            date <= DateOnly.FromDateTime(DateTime.Today));

        var phone = TextField("Telephone");
        Require(() => phone.Text.Any(char.IsDigit)
            && phone.Text.All(c => char.IsDigit(c) || " +-()/.".Contains(c)));
        var email = TextField("Email");
        Require(() =>
            MailAddress.TryCreate(email.Text.Trim(), out var address) && address.Address == email.Text.Trim());

        return new PersonInputs(name, surname, birth, phone, email,
            TextField("Street"), TextField("House number"), TextField("City"), TextField("Country"));
    }

    private static Address ReadAddress(PersonInputs input) => new()
    {
        Street = input.Street.Text.Trim(),
        Number = input.Number.Text.Trim(),
        City = input.City.Text.Trim(),
        Country = input.Country.Text.Trim()
    };

    private TextBox TextField(string label, string initial = "")
    {
        var input = new TextBox { Text = initial };
        AddField(label, input);
        Require(() =>
            !string.IsNullOrWhiteSpace(input.Text) && input.Text.IndexOfAny(new[] { '|', '\r', '\n' }) < 0);
        return input;
    }

    private TextBox IntegerField(string label, int min, int max = int.MaxValue, string initial = "")
    {
        var input = TextField(label, initial);
        Require(() =>
            int.TryParse(input.Text, out int value) && value >= min && value <= max);
        return input;
    }

    private ComboBox ChoiceField(string label, System.Collections.IEnumerable values)
    {
        var input = new ComboBox { ItemsSource = values };
        AddField(label, input);
        Require(() => input.SelectedItem is not null);
        return input;
    }

    private void AddField(string label, Control input)
    {
        var row = new DockPanel { Margin = new Thickness(0, 3, 0, 3) };
        var fieldLabel = new Label { Content = label, Width = 175, Target = input };
        DockPanel.SetDock(fieldLabel, Dock.Left);
        row.Children.Add(fieldLabel);
        row.Children.Add(input);
        _fields.Children.Add(row);
    }

    private void Require(Func<bool> isValid) => _rules.Add(isValid);

    private bool RefreshValidation()
    {
        _confirm.IsEnabled = _rules.All(isValid => isValid());
        return _confirm.IsEnabled;
    }

    private AddEntityWindow Complete(Func<object> create)
    {
        AddHandler(TextBoxBase.TextChangedEvent, new TextChangedEventHandler((_, _) => RefreshValidation()), true);
        AddHandler(Selector.SelectionChangedEvent, new SelectionChangedEventHandler((_, _) => RefreshValidation()), true);
        _confirm.Click += (_, _) =>
        {
            if (!RefreshValidation())
                return;

            Result = create();
            DialogResult = true;
        };
        RefreshValidation();
        return this;
    }

    private static bool TryPrice(string text, out decimal value) =>
        decimal.TryParse(text.Trim(), NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign,
            CultureInfo.CurrentCulture, out value) && value >= 0;

    private static bool SameCode(string existing, string entered) =>
        string.Equals(existing.Trim(), entered.Trim(), StringComparison.OrdinalIgnoreCase);

    private sealed record PersonInputs(TextBox Name, TextBox Surname, TextBox Birth, TextBox Phone,
        TextBox Email, TextBox Street, TextBox Number, TextBox City, TextBox Country);

    private sealed record Choice<T>(string Label, T Value)
    {
        public override string ToString() => Label;
    }
}
