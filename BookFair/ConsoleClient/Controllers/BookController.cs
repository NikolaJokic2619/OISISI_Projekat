using ConsoleClient.MenuBar;
using ConsoleClient.Utils;
using Core.DAO;
using Core.Models;

namespace ConsoleClient.Controllers
{
    class BookController : Menu
    {
        private readonly BookDAO _booksDAO;
        private readonly AuthorDAO _authorDao;
        private readonly PublisherDAO _publisherDao;
        private readonly ShopingDAO _shoppingDao;
        private readonly VisitorDAO _visitorDao;
        public BookController(BookDAO bookDAO, AuthorDAO authorDao, PublisherDAO publisherDao, ShopingDAO shopingDAO, VisitorDAO visitorDAO)
        {
            _booksDAO = bookDAO;
            _authorDao = authorDao;
            _publisherDao = publisherDao;
            _shoppingDao = shopingDAO;
            _visitorDao = visitorDAO;
        }

        public string Title => "Books";

        public void RunMenu()
        {
            while (true)
            {
                ShowMenu();
                string? input = Console.ReadLine()?.Trim();

                switch (input)
                {
                    case "1":
                        ShowAllBooks();
                        break;
                    case "2":
                        AddBooks();
                        break;
                    case "3":
                        UpdateBooks();
                        break;
                    case "4":
                        RemoveBooks();
                        break;
                    case "0":
                        return;
                    case null:
                        return;
                    default:
                        Console.WriteLine("Invalid option!");
                        break;
                }
            }
        }

        public void ShowMenu()
        {
            Console.WriteLine($"\n--- {Title} ---");
            Console.WriteLine("1 - Show all books");
            Console.WriteLine("2 - Add a new book");
            Console.WriteLine("3 - Update a book");
            Console.WriteLine("4 - Remove a book");
            Console.WriteLine("0 - Exit");
            Console.WriteLine("Choose an option: ");
        }

        public void ShowAllBooks()
        {
            List<Book> books = _booksDAO.GetAllBooks();

            if (books.Count == 0)
            {
                Console.WriteLine("No books found");
                return;
            }

            foreach (Book book in books)
            {
                PrintBook(book);
            }
        }

        public static void PrintBook(Book book)
        {
            Console.WriteLine($" BOOK #{book.Id}");

            Console.WriteLine($" Title:             {book.Title}");
            Console.WriteLine($" ISBN:              {book.Isbn}");
            Console.WriteLine($" Publication year:  {book.PublicationYear}");
            Console.WriteLine($" Genre of the book:      {book.Genre}");
            Console.WriteLine($" Price:             {book.Price:F2}");
            Console.WriteLine($" Publisher ID:      {book.PublisherId}");
            Console.WriteLine($" Number of pages:      {book.PageCount}");

            Console.WriteLine(" Authors:");

            foreach (Author author in book.Authors)
            {
                Console.WriteLine($" - {author.Name} {author.Surname}");
            }
        }

        public Book? InputBook()
        {
            Console.WriteLine("\n--- Enter book information ---");

            Publisher? publisher = ConsoleInput.SelectRecord(
                "Publisher", "Add a publisher first.",
                _publisherDao.GetAllPublishers(), item => item.Id, item => item.NameOfThePublisher);

            if (publisher is null)
            {
                return null;
            }

            List<int> authorIds = new();
            List<Author> availableAuthors = new(_authorDao.GetAllAuthors());

            if (availableAuthors.Count == 0)
            {
                Console.WriteLine("Add an author first.");
                return null;
            }

            while (availableAuthors.Count > 0)
            {
                Author? author = ConsoleInput.SelectRecord(
                    "Author", "No authors available.",
                    availableAuthors, item => item.Id, item => $"{item.Name} {item.Surname}");

                if (author is null)
                {
                    return null;
                }

                authorIds.Add(author.Id);
                availableAuthors.Remove(author);

                if (availableAuthors.Count == 0 ||
                    ConsoleInput.ReadChoice("Add another author (Y/N): ", "Y", "N") == "N")
                {
                    break;
                }
            }

            return new Book
            {
                Title = ConsoleInput.ReadRequiredText("Title: "),
                Isbn = ConsoleInput.ReadRequiredText("ISBN: "),
                PublicationYear = ConsoleInput.ReadInt("Publication year: "),
                Price = ConsoleInput.ReadDecimalInRange("Price: ", 0),
                PublisherId = publisher.Id,
                AuthorID = authorIds,
                PageCount = ConsoleInput.ReadIntInRange("Number of pages: ", 1),
                Genre = ConsoleInput.ReadRequiredText("Genre of the book: ")
            };
        }

        public void AddBooks()
        {
            Book? input = InputBook();
            if (input is null)
            {
                return;
            }

            Book book = _booksDAO.AddBook(input);
            Console.WriteLine($"ID of the added book: {book.Id}");
        }

        public void UpdateBooks()
        {
            int id = ConsoleInput.ReadInt("Book ID: ");
            Book? book = _booksDAO.GetBookById(id);

            if (book is null)
            {
                Console.WriteLine("Book does not exist!");
                return;
            }

            Console.WriteLine("Current book:");
            PrintBook(book);

            Console.WriteLine("Enter all new values:");
            Book? updatedBook = InputBook();
            if (updatedBook is null)
            {
                return;
            }
            updatedBook.Id = id;
            updatedBook.PurchasedBy = book.PurchasedBy;
            updatedBook.WishlistedBy = book.WishlistedBy;

            _booksDAO.UpdateBook(updatedBook);
            Console.WriteLine("Book updated.");
        }

        public void RemoveBooks()
        {
            int id = ConsoleInput.ReadInt("Book ID: ");

            bool hasPurchases = _shoppingDao.GetAllShopings().Any(purchase => purchase.BookId == id);
            bool isWishlisted = _visitorDao.GetAllVisitors().Any(visitor => visitor.WishListBookIds.Contains(id));

            if (hasPurchases || isWishlisted)
            {
                Console.WriteLine("Cannot remove a book with purchases or wishlist entries.");
                return;
            }

            Book? removedBook = _booksDAO.RemoveBook(id);

            if (removedBook is null)
            {
                Console.WriteLine("Book not found.");
                return;
            }

            Console.WriteLine("Book removed.");
        }
    }
}