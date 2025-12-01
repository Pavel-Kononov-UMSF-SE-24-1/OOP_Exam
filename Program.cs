
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using System.IO;

namespace DeliveryServiceApp
{
    // 1. iнтерфейси

    // Власний iнтерфейс для управлiння меню
    public interface IMenu
    {
        void AddDish(Dish dish);
        Dish GetDishById(int dishId);
        List<Dish> GetAllDishes();
        IEnumerable<Dish> GetDishesUnderPrice(decimal maxPrice);
    }

    // Власний iнтерфейс для роботи з файлами (JSON/XML)
    public interface IDataManager
    {
        Task SaveDataAsync<T>(string filePath, T data);
        Task<T> LoadDataAsync<T>(string filePath);
    }

    // 2. Класи даних

    public class Dish
    {
        // Властивостi
        public int DishId { get; set; }
        public string Name { get; set; }
        public decimal Price { get; set; }

        // Конструктор за замовчуванням (для JSON)
        public Dish() { }

        // Конструктор з параметрами
        public Dish(int dishId, string name, decimal price)
        {
            DishId = dishId;
            Name = name;
            Price = price;
        }

        // Метод
        public override string ToString()
        {
            return $"{DishId}. {Name} - {Price:C}";
        }
    }

    public class OrderItem : Dish
    {
        // Властивiсть
        public int Quantity { get; set; }

        // Конструктор
        public OrderItem(Dish dish, int quantity) : base(dish.DishId, dish.Name, dish.Price)
        {
            Quantity = quantity;
        }

        public OrderItem() { } // Для JSON

        // Метод
        public decimal GetTotalItemPrice()
        {
            return Price * Quantity;
        }
    }

    public class Customer
    {
        // Властивостi
        public int CustomerId { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public string PhoneNumber { get; set; }

        // Конструктор за замовчуванням
        public Customer() { }

        // Конструктор з параметрами
        public Customer(int customerId, string firstName, string lastName, string phoneNumber)
        {
            CustomerId = customerId;
            FirstName = firstName;
            LastName = lastName;
            PhoneNumber = phoneNumber;
        }

        // Метод
        public override string ToString()
        {
            return $"{CustomerId}: {FirstName} {LastName} ({PhoneNumber})";
        }
    }

    public class Order
    {
        // Властивостi
        public int OrderId { get; set; }
        public int CustomerId { get; set; }
        public DateTime OrderDate { get; set; }
        public bool IsCompleted { get; set; } = false;

        // Колекцiя (List<T>)
        public List<OrderItem> Items { get; set; } = new List<OrderItem>();

        // Конструктор
        public Order()
        {
            OrderDate = DateTime.Now;
        }

        // Метод: пiдрахунок загальної суми замовлення
        public decimal CalculateTotal()
        {
            return Items.Sum(item => item.GetTotalItemPrice());
        }

        // Метод: додати страву до замовлення
        public void AddItem(Dish dish, int quantity)
        {
            var existingItem = Items.FirstOrDefault(i => i.DishId == dish.DishId);
            if (existingItem != null)
            {
                existingItem.Quantity += quantity;
            }
            else
            {
                Items.Add(new OrderItem(dish, quantity));
            }
        }
    }

    // 3. Класи менеджерів та сервісів
 

    // Реалiзацiя iнтерфейсу IDataManager для JSON
    public class JsonDataManager : IDataManager 
    {
        private readonly JsonSerializerOptions _options = new JsonSerializerOptions { WriteIndented = true };

        public async Task SaveDataAsync<T>(string filePath, T data)
        {
            try
            {
                string jsonString = JsonSerializer.Serialize(data, _options);
                await File.WriteAllTextAsync(filePath, jsonString);
                Console.WriteLine($"\nДанi успiшно збережено у {filePath}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"\nПомилка збереження даних у {filePath}: {ex.Message}");
            }
        }

        public async Task<T> LoadDataAsync<T>(string filePath)
        {
            if (!File.Exists(filePath))
            {
                // Повернення пустої колекцiї/значення
                return Activator.CreateInstance<T>();
            }

            try
            {
                string jsonString = await File.ReadAllTextAsync(filePath);
                return JsonSerializer.Deserialize<T>(jsonString);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"\nПомилка завантаження даних з {filePath}: {ex.Message}");
                return Activator.CreateInstance<T>();
            }
        }
    }

    // Реалiзацiя власного iнтерфейсу IMenu та стандартного ICloneable
    public class MenuManager : IMenu, ICloneable
    {
        // Колекцiя (Dictionary<TKey, TValue>)
        private Dictionary<int, Dish> _menu;

        // Конструктор
        public MenuManager(List<Dish> initialMenu)
        {
            // Використання LINQ ToDictionary
            _menu = initialMenu.ToDictionary(d => d.DishId);
        }

        // Методи з IMenu
        public void AddDish(Dish dish)
        {
            if (!_menu.ContainsKey(dish.DishId))
            {
                _menu.Add(dish.DishId, dish);
                Console.WriteLine($"\nДодано страву: {dish.Name}");
            }
            else
            {
                Console.WriteLine($"\nСтрава з ID {dish.DishId} вже iснує.");
            }
        }

        public Dish GetDishById(int dishId)
        {
            return _menu.GetValueOrDefault(dishId);
        }

        public List<Dish> GetAllDishes()
        {
            return _menu.Values.ToList();
        }

        public IEnumerable<Dish> GetDishesUnderPrice(decimal maxPrice)
        {
            // Використання LINQ
            return _menu.Values.Where(d => d.Price <= maxPrice);
        }

        // Метод з ICloneable
        public object Clone()
        {
            return new MenuManager(this.GetAllDishes());
        }
    }

    public class DeliveryService
    {
        // Колекцiї для зберiгання даних
        public List<Customer> Customers { get; set; }
        public List<Order> Orders { get; set; }
        public MenuManager Menu { get; private set; }

        // Конструктор
        public DeliveryService(List<Customer> customers, List<Order> orders, List<Dish> menuDishes)
        {
            Customers = customers;
            Orders = orders;
            Menu = new MenuManager(menuDishes);
        }

        // Метод: Реєстрацiя клiєнта
        public void RegisterCustomer(Customer newCustomer)
        {
            if (Customers.Any(c => c.CustomerId == newCustomer.CustomerId))
            {
                Console.WriteLine($"\n⚠Клiєнт з ID {newCustomer.CustomerId} вже зареєстрований.");
                return;
            }
            Customers.Add(newCustomer);
            Console.WriteLine($"\nКлiєнт {newCustomer.LastName} зареєстрований.");
        }

        // Метод: Створення нового замовлення
        public Order CreateNewOrder(int customerId)
        {
            var customer = Customers.FirstOrDefault(c => c.CustomerId == customerId);
            if (customer == null)
            {
                Console.WriteLine("\nКлiєнт не знайдений.");
                return null;
            }

            int nextOrderId = Orders.Any() ? Orders.Max(o => o.OrderId) + 1 : 1;
            var newOrder = new Order { OrderId = nextOrderId, CustomerId = customerId };
            Orders.Add(newOrder);
            Console.WriteLine($"\nСтворено нове замовлення №{newOrder.OrderId} для {customer.LastName}.");
            return newOrder;
        }

        // Метод: Пiдрахунок суми замовлень клiєнта по прiзвищу
        public decimal CalculateCustomerTotalByLastName(string lastName)
        {
            var customer = Customers.FirstOrDefault(c => c.LastName.Equals(lastName, StringComparison.OrdinalIgnoreCase));
            if (customer == null)
            {
                Console.WriteLine($"\nКлiєнт з прiзвищем '{lastName}' не знайдений.");
                return 0m;
            }

            // Використання LINQ для фiльтрацiї та сумування
            decimal total = Orders
                .Where(o => o.CustomerId == customer.CustomerId && o.IsCompleted)
                .Sum(o => o.CalculateTotal());

            return total;
        }

        // Метод: Визначення загальної суми виручки
        public decimal CalculateTotalRevenue()
        {
            // Використання LINQ
            return Orders.Where(o => o.IsCompleted).Sum(o => o.CalculateTotal());
        }
    }

    // 4. ОСНОВНА ЛОГiКА ПРОГРАМИ (КЛАС Program)

    class Program
    {
        // Шляхи до JSON-файлiв
        private const string CustomersFile = "customers.json";
        private const string OrdersFile = "orders.json";
        private const string MenuFile = "menu.json";

        static IDataManager _dataManager = new JsonDataManager();
        static DeliveryService _service;

        static async Task Main(string[] args)
        {
            await LoadData();
            await RunMenu();
        }

        // Завантаження даних при стартi
        static async Task LoadData()
        {
            var customers = await _dataManager.LoadDataAsync<List<Customer>>(CustomersFile) ?? new List<Customer>();
            var orders = await _dataManager.LoadDataAsync<List<Order>>(OrdersFile) ?? new List<Order>();
            var menuDishes = await _dataManager.LoadDataAsync<List<Dish>>(MenuFile);

            // Якщо меню порожнє, створюємо початковi данi
            if (menuDishes == null || !menuDishes.Any())
            {
                menuDishes = new List<Dish>
                {
                    new Dish(1, "Борщ", 85.00m),
                    new Dish(2, "Вареники з картоплею", 120.50m),
                    new Dish(3, "Котлета по-київськи", 150.00m),
                    new Dish(4, "Салат 'Цезар'", 130.00m)
                };
                await _dataManager.SaveDataAsync(MenuFile, menuDishes);
            }

            _service = new DeliveryService(customers, orders, menuDishes);
            Console.WriteLine("\nСистема доставки їжi запущена. Данi завантажено.");
        }

        // Збереження даних перед виходом
        static async Task SaveData()
        {
            await _dataManager.SaveDataAsync(CustomersFile, _service.Customers);
            await _dataManager.SaveDataAsync(OrdersFile, _service.Orders);
            await _dataManager.SaveDataAsync(MenuFile, _service.Menu.GetAllDishes());
        }

        // Основне консольне меню
        static async Task RunMenu()
        {
            bool isRunning = true;
            while (isRunning)
            {
                Console.WriteLine("\n=============================================");
                Console.WriteLine("           КУР'ЄРСЬКА СЛУЖБА ДОСТАВКИ ЇЖI");
                Console.WriteLine("=============================================");
                Console.WriteLine("1. Переглянути меню");
                Console.WriteLine("2. Ввести нову страву (додавання в меню)");
                Console.WriteLine("3. Зареєструвати клiєнта");
                Console.WriteLine("4. Створити нове замовлення");
                Console.WriteLine("5. Розрахувати суму замовлень клiєнта (за прiзвищем)");
                Console.WriteLine("6. Визначити загальну виручку");
                Console.WriteLine("0. Зберегти та Вийти");
                Console.Write("Ваш вибiр: ");

                var choice = Console.ReadLine();
                Console.WriteLine("---------------------------------------------");

                switch (choice)
                {
                    case "1":
                        DisplayMenu();
                        break;
                    case "2":
                        AddDishToMenu();
                        break;
                    case "3":
                        RegisterNewCustomer();
                        break;
                    case "4":
                        CreateOrderFlow();
                        break;
                    case "5":
                        CalculateCustomerTotal();
                        break;
                    case "6":
                        CalculateRevenue();
                        break;
                    case "0":
                        await SaveData();
                        isRunning = false;
                        break;
                    default:
                        Console.WriteLine("Невiрний вибiр. Спробуйте ще.");
                        break;
                }
            }
        }

        static void DisplayMenu()
        {
            Console.WriteLine("\nМЕНЮ СТРАВ:");
            foreach (var dish in _service.Menu.GetAllDishes())
            {
                Console.WriteLine(dish);
            }
        }

        static void AddDishToMenu()
        {
            Console.Write("Введiть ID нової страви: ");
            if (!int.TryParse(Console.ReadLine(), out int id)) return;

            Console.Write("Введiть назву страви: ");
            string name = Console.ReadLine();

            Console.Write("Введiть цiну страви (наприклад, 120.50): ");
            // Замiна коми на крапку, якщо введено неправильно
            if (!decimal.TryParse(Console.ReadLine().Replace('.', ','), out decimal price))
            {
                Console.WriteLine("Невiрний формат цiни.");
                return;
            }

            _service.Menu.AddDish(new Dish(id, name, price));
        }

        static void RegisterNewCustomer()
        {
            int nextId = _service.Customers.Any() ? _service.Customers.Max(c => c.CustomerId) + 1 : 101;
            Console.WriteLine($"Реєстрацiя нового клiєнта (ID: {nextId})");

            Console.Write("Введiть iм'я: ");
            string firstName = Console.ReadLine();

            Console.Write("Введiть прiзвище: ");
            string lastName = Console.ReadLine();

            Console.Write("Введiть телефон: ");
            string phone = Console.ReadLine();

            _service.RegisterCustomer(new Customer(nextId, firstName, lastName, phone));
        }

        static void CreateOrderFlow()
        {
            Console.Write("Введiть ID клiєнта, який робить замовлення: ");
            if (!int.TryParse(Console.ReadLine(), out int customerId)) return;

            var order = _service.CreateNewOrder(customerId);
            if (order == null) return;

            bool addingItems = true;
            while (addingItems)
            {
                DisplayMenu();
                Console.Write("\nВведiть ID страви для додавання (або 0 для завершення замовлення): ");
                if (!int.TryParse(Console.ReadLine(), out int dishId)) continue;

                if (dishId == 0)
                {
                    addingItems = false;
                    continue;
                }

                var dish = _service.Menu.GetDishById(dishId);
                if (dish == null)
                {
                    Console.WriteLine("Страва з таким ID не знайдена.");
                    continue;
                }

                Console.Write($"Введiть кiлькiсть '{dish.Name}': ");
                if (!int.TryParse(Console.ReadLine(), out int quantity) || quantity <= 0)
                {
                    Console.WriteLine("Невiрна кiлькiсть.");
                    continue;
                }

                order.AddItem(dish, quantity);
                Console.WriteLine($"Додано {quantity} x {dish.Name}. Поточна сума: {order.CalculateTotal():C}");
            }

            Console.Write("Замовлення завершено? (Y/N): ");
            if (Console.ReadLine().ToUpper() == "Y")
            {
                order.IsCompleted = true;
                Console.WriteLine($"\nЗамовлення №{order.OrderId} завершено. Загальна сума: {order.CalculateTotal():C}");
            }
            else
            {
                Console.WriteLine($"\nЗамовлення №{order.OrderId} збережено як незавершене.");
            }
        }

        static void CalculateCustomerTotal()
        {
            Console.Write("Введiть прiзвище клiєнта: ");
            string lastName = Console.ReadLine();

            decimal total = _service.CalculateCustomerTotalByLastName(lastName);
            if (total > 0)
            {
                Console.WriteLine($"\nЗагальна сума завершених замовлень для клiєнта '{lastName}': **{total:C}**");
            }
        }

        static void CalculateRevenue()
        {
            decimal revenue = _service.CalculateTotalRevenue();
            Console.WriteLine($"\nЗагальна сума виручки (всi завершенi замовлення):{revenue:C}");
        }
    }
}