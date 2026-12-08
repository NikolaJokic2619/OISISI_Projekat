using ConsoleClient.Controllers;
using ConsoleClient.MenuBar;
using Core.DAO;
using Core.Models;

try
{
    AddressDAO addressDao = new();
    AuthorDAO authorDao = new();
    BookDAO bookDao = new();
    VisitorDAO visitorDao = new(bookDao);
    PublisherDAO publisherDao = new(authorDao);
    ShopingDAO shoppingDao = new(visitorDao, bookDao);

    foreach (Visitor visitor in visitorDao.GetAllVisitors())
    {
        visitor.Address = addressDao.GetAddressById(visitor.AddressId);
    }


    Menu[] menus =
    {
        new AddressController(addressDao, authorDao, visitorDao),
        new AuthorController(authorDao, addressDao, publisherDao),
        new BookController(bookDao),
        new VisitorController(visitorDao, addressDao, shoppingDao),
        new PublisherController(publisherDao),
        new ShoppingController(shoppingDao, visitorDao, bookDao)
    };

    new MainMenu(menus).Run();
}
catch (EndOfStreamException)
{
    Console.WriteLine("\nInput closed. Application stopped.");
}
