
using ConsoleClient.MenuBar;
using ConsoleClient.Utils;
using Core.DAO;
using Core.Models;

namespace ConsoleClient.Controllers
{
    class PublisherController : Menu
    {
        private readonly PublisherDAO _publishersDAO;
        private readonly AuthorDAO _authorDao;
        private readonly BookDAO _bookDao;

        public PublisherController(PublisherDAO publisherDAO, AuthorDAO authorDao, BookDAO bookDao)
        {
            _publishersDAO = publisherDAO;
            _authorDao = authorDao;
            _bookDao = bookDao;
        }

        public string Title => "Publishers";

        public void RunMenu()
        {
            while (true)
            {
                ShowMenu();
                string? input = Console.ReadLine()?.Trim();

                switch (input)
                {
                    case "1":
                        ShowAllPublishers();
                        break;
                    case "2":
                        AddPublishers();
                        break;
                    case "3":
                        UpdatePublishers();
                        break;
                    case "4":
                        RemovePublishers();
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
            Console.WriteLine("1 - Show all publishers");
            Console.WriteLine("2 - Add a new publisher");
            Console.WriteLine("3 - Update a publisher");
            Console.WriteLine("4 - Remove a publisher");
            Console.WriteLine("0 - Exit");
            Console.WriteLine("Choose an option: ");
        }

        public void ShowAllPublishers()
        {
            List<Publisher> publishers = _publishersDAO.GetAllPublishers();

            if (publishers.Count == 0)
            {
                Console.WriteLine("No publishers found");
                return;
            }

            foreach (Publisher publisher in publishers)
            {
                PrintPublisher(publisher);
            }
        }

        public static void PrintPublisher(Publisher publisher)
        {
            Console.WriteLine($" PUBLISHER #{publisher.Id}");

            Console.WriteLine($" Name:              {publisher.NameOfThePublisher}");
            Console.WriteLine($" Chief author ID:   {publisher.ChiefAuthorId}");
            Console.WriteLine($" Number of authors: {publisher.ListOfAuthors?.Count ?? 0}");
            Console.WriteLine($" Number of books:   {publisher.ListOfBooks?.Count ?? 0}");
        }

        public Publisher? InputPublisher()
        {
            Console.WriteLine("\n--- Enter publisher information ---");

            List<Author> eligibleAuthors = _authorDao.GetAllAuthors()
                .Where(author => author.YearsOfExperience >= 5)
                .ToList();

            Author? chief = ConsoleInput.SelectRecord(
                "Chief author",
                "Add an author with at least five years of experience first.",
                eligibleAuthors,
                author => author.Id,
                author => $"{author.Name} {author.Surname}");

            if (chief is null)
            {
                return null;
            }

            return new Publisher
            {
                NameOfThePublisher = ConsoleInput.ReadRequiredText("Publisher name: "),
                Password = ConsoleInput.ReadRequiredText("Password: "),
                ChiefAuthorId = chief.Id
            };
        }

        public void AddPublishers()
        {
            Publisher? input = InputPublisher();

            if (input is null)
            {
                return;
            }

            Publisher publisher = _publishersDAO.AddPublisher(input);
            Console.WriteLine($"ID of the added publisher: {publisher.Id}");
        }

        public void UpdatePublishers()
        {
            int id = ConsoleInput.ReadInt("Publisher ID: ");
            Publisher? publisher = _publishersDAO.GetPublisherById(id);

            if (publisher is null)
            {
                Console.WriteLine("Publisher does not exist!");
                return;
            }

            Console.WriteLine("Current publisher:");
            PrintPublisher(publisher);

            Console.WriteLine("Enter all new values:");

            Publisher? updatedPublisher = InputPublisher();

            if (updatedPublisher is null)
            {
                return;
            }

            updatedPublisher.Id = id;
            _publishersDAO.UpdatePublisher(updatedPublisher);
            Console.WriteLine("Publisher updated.");
        }

        public void RemovePublishers()
        {
            int id = ConsoleInput.ReadInt("Publisher ID: ");

            if (_bookDao.GetAllBooks().Any(book => book.PublisherId == id))
            {
                Console.WriteLine("Cannot remove a publisher with registered books.");
                return;
            }

            Publisher? removedPublisher = _publishersDAO.RemovePublisher(id);

            if (removedPublisher is null)
            {
                Console.WriteLine("Publisher not found.");
                return;
            }

            Console.WriteLine("Publisher removed.");
        }
    }
}
