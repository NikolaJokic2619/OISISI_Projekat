using ConsoleClient.Controllers;
using ConsoleClient.MenuBar;
using Core.DAO;
using Core.Models;

try
{
    AddressDAO addressDao = new();
    AuthorDAO authorDao = new();
    BookDAO bookDao = new();
    VisitorDAO visitorDao = new();
    PublisherDAO publisherDao = new();
    ShopingDAO shoppingDao = new(visitorDao, bookDao);

    foreach (Book book in bookDao.GetAllBooks())
    {
        foreach (int authorId in book.AuthorID)
        {
            Author? author = authorDao.GetAuthorById(authorId);

            if (author != null)
            {
                book.Authors.Add(author);
                author.Books.Add(book);
            }
        }
    }

    foreach (Visitor visitor in visitorDao.GetAllVisitors())
    {
        Address? address = addressDao.GetAddressById(visitor.AddressId);

        if (address != null)
        {
            visitor.Address = address;
        }
        else
        {
            Console.WriteLine($"The following address was not found for visitor: {address}");
        }

    }

    foreach (Author author in authorDao.GetAllAuthors())
    {
        Address? address = addressDao.GetAddressById(author.AddressId);

        if (address != null)
        {
            author.Address = address;
        }
        else
        {
            Console.WriteLine($"The following address was not found for author: {address}");
        }

    }

    foreach (Visitor visitor in visitorDao.GetAllVisitors())
    {
        visitor.WishList.Clear();

        foreach (int bookId in visitor.WishListBookIds)
        {
            Book? book = bookDao.GetBookById(bookId);

            if (book != null)
            {
                visitor.WishList.Add(book);
            }
        }
    }


    Menu[] menus =
    {
        new AddressController(addressDao, authorDao, visitorDao),
        new AuthorController(authorDao, addressDao, publisherDao),
        new BookController(bookDao),
        new VisitorController(visitorDao, addressDao),
        new PublisherController(publisherDao),
        new ShoppingController(shoppingDao, visitorDao, bookDao)
    };

    new MainMenu(menus).Run();
}
catch (EndOfStreamException)
{
    Console.WriteLine("\nInput closed. Application stopped.");
}
