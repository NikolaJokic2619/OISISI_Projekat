using Core.Models;
using Core.Storage;
using System;
using System.Collections.Generic;
using System.Text;

namespace Core.DAO
{
    public class BookDAO
    {
        private readonly List<Book> _books;
        private readonly Storage<Book> _storage;
        private readonly AuthorDAO _authorDao;
        private readonly PublisherDAO _publisherDao;

        public BookDAO(AuthorDAO authorDao, PublisherDAO publisherDao)
        {
            _authorDao = authorDao;
            _publisherDao = publisherDao;
            _storage = new Storage<Book>("book.csv");
            _books = _storage.Load();

            ConnectBooks();
        }

        private void ConnectBooks()
        {
            foreach (Author author in _authorDao.GetAllAuthors())
            {
                author.Books.Clear();
            }

            foreach (Publisher publisher in _publisherDao.GetAllPublishers())
            {
                publisher.ListOfBooks.Clear();
                publisher.ListOfAuthors.Clear();
            }

            foreach (Book book in _books)
            {
                book.Authors.Clear();

                foreach (int authorId in book.AuthorID.Distinct())
                {
                    Author? author = _authorDao.GetAuthorById(authorId);

                    if (author is not null)
                    {
                        book.Authors.Add(author);
                        author.Books.Add(book);
                    }
                }

                book.Publisher = _publisherDao.GetPublisherById(book.PublisherId);

                if (book.Publisher is not null)
                {
                    book.Publisher.ListOfBooks.Add(book);
                }
            }

            foreach (Publisher publisher in _publisherDao.GetAllPublishers())
            {
                publisher.ListOfAuthors = publisher.ListOfBooks
                    .SelectMany(book => book.Authors)
                    .DistinctBy(author => author.Id)
                    .ToList();
            }
        }

        private int GenerateID()
        {
            return _books.Count == 0 ? 0 : checked(_books.Max(a => a.Id) + 1);
        }

        public Book AddBook(Book book)
        {
            book.Id = GenerateID();
            _books.Add(book);
            _storage.Save(_books);
            ConnectBooks();
            return book;
        }

        public bool AddAuthorToBook(int bookId, int authorId)
        {
            var book = GetBookById(bookId);

            if (book == null || _authorDao.GetAuthorById(authorId) == null ||
                book.AuthorID.Contains(authorId))
                return false;

            book.AuthorID.Add(authorId);

            try
            {
                _storage.Save(_books);
            }
            catch
            {
                book.AuthorID.Remove(authorId);
                throw;
            }

            ConnectBooks();

            return true;
        }

        public bool RemoveAuthorFromBook(int bookId, int authorId)
        {
            var book = GetBookById(bookId);

            if (book == null || !book.AuthorID.Contains(authorId))
                return false;

            var previousIds = book.AuthorID;

            book.AuthorID = previousIds
                .Where(id => id != authorId)
                .ToList();

            try
            {
                _storage.Save(_books);
            }
            catch
            {
                book.AuthorID = previousIds;
                throw;
            }

            ConnectBooks();

            return true;
        }

        public Book UpdateBook(Book book)
        {
            Book oldBook = GetBookById(book.Id);
            if (oldBook == null)
            {
                return null;
            }

            oldBook.Isbn = book.Isbn;
            oldBook.Title = book.Title;
            oldBook.Genre = book.Genre;
            oldBook.PublicationYear = book.PublicationYear;
            oldBook.Price = book.Price;
            oldBook.PageCount = book.PageCount;
            oldBook.AuthorID = book.AuthorID;
            oldBook.PublisherId = book.PublisherId;
            oldBook.PurchasedBy = book.PurchasedBy;
            oldBook.WishlistedBy = book.WishlistedBy;

            _storage.Save(_books);
            ConnectBooks();

            return oldBook;
        }

        public Book RemoveBook(int id)
        {
            Book removingBook = GetBookById(id);
            if (removingBook == null)
            {
                return null;
            }

            _books.Remove(removingBook);
            _storage.Save(_books);
            ConnectBooks();
            return removingBook;
        }

        public Book? GetBookById(int id)
        {
            return _books.Find(v => v.Id == id);
        }

        public List<Book> GetAllBooks()
        {
            return _books;
        }

        public void Save()
        {
            _storage.Save(_books);
        }
        public List<Book> GetAllBooks(int page, int pageSize, string sortCriteria, SortDirection sortDirection)
        {
            IEnumerable<Book> books = _books;

            switch (sortCriteria)
            {
                case "Isbn":
                    books = _books.OrderBy(x => x.Isbn);
                    break;
                case "Title":
                    books = _books.OrderBy(x => x.Title);
                    break;
                case "Genre":
                    books = _books.OrderBy(x => x.Genre);
                    break;
                case "PublicationYear":
                    books = _books.OrderBy(x => x.PublicationYear);
                    break;
                case "Price":
                    books = _books.OrderBy(x => x.Price);
                    break;
                case "PageCount":
                    books = _books.OrderBy(x => x.PageCount);
                    break;
                case "PublisherId":
                    books = _books.OrderBy(x => x.PublisherId);
                    break;
            }

            if (sortDirection == SortDirection.Descending)
            {
                books = books.Reverse();
            }

            books = books.Skip((page - 1) * pageSize).Take(pageSize);

            return books.ToList();
        }
    }
}
