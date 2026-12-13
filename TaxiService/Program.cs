using System;
using System.Text;
using System.Globalization;

class Program
{
    static void Main()
    {
        Console.OutputEncoding = Encoding.UTF8;
        bool running = true;
const int Capacity = 100;
double[] costs = new double[Capacity];
int count = 0;
                // Сховище поїздок
        int[] ids = new int[Capacity];
        string[] drivers = new string[Capacity];
        DateTime[] dates = new DateTime[Capacity];
        string[] pickupAddresses = new string[Capacity];
        string[] destinationAddresses = new string[Capacity];
        double[] distances = new double[Capacity];
        double[] rates = new double[Capacity];
        int[] paymentIds = new int[Capacity];

        int rideCount = 0;
        int nextId = 1;
        while (running)
        {
            ShowMenu();
            string choice = Console.ReadLine() ?? "";

            switch (choice)
            {
                case "1": ShowAbout(); break;
                case "2": ShowFareTable(); break;
                case "3": ShowDriversTable(); break;
                    case "4":
    if (count >= Capacity)
    {
        Console.WriteLine("Сховище заповнене.");
        break;
    }

    double cost = ReadDouble("Вартість поїздки, грн: ", 0, 100000);
    AddValue(costs, ref count, cost, Capacity);
    break;

    case "5":
    ShowValues(costs, count);
    break;
                    case "6":
    FindMax(costs, count, out double max, out int number);

    if (number == -1)
        Console.WriteLine("Записів поки немає.");
    else
        Console.WriteLine($"Поїздка №{number}: {max:F2} грн");

    break;

    case "7":
    ShowParameterExperiment();
    break;
                    case "8":
    if (count == 0)
    {
        Console.WriteLine("Сховище порожнє.");
        break;
    }

    int removeNumber = ReadInt("Номер для видалення: ", 1, int.MaxValue);
    RemoveAt(costs, ref count, removeNumber - 1);
    break;

    case "9":
    Statistics(costs, count, out double sum, out double average);

    Console.WriteLine($"Кількість поїздок: {count}");
    Console.WriteLine($"Загальна вартість: {sum:F2} грн");
    Console.WriteLine($"Середня вартість: {average:F2} грн");
    break;


                    
                
            case "10":
    AddRide(ids, drivers, dates, pickupAddresses,
        destinationAddresses, distances, rates,
        paymentIds, ref rideCount, ref nextId);
                    break;
                    
               
            case "11":
    ShowRides(ids, drivers, dates, pickupAddresses,
        destinationAddresses, distances, rates,
        paymentIds, rideCount);
    break;
                case "12":
    FillTestRides(ids, drivers, dates, pickupAddresses,
        destinationAddresses, distances, rates,
        paymentIds, ref rideCount, ref nextId);
    break;
                case "0": running = false; break;
                default:
                    Console.WriteLine("Немає такого пункту.");
                    break;
            }

            if (running)
                Pause();
        }
    }

    static void ShowMenu()
    {
        Console.WriteLine("=== Служба таксі ===");
        Console.WriteLine("1 — Про програму");
        Console.WriteLine("2 — Таблиця вартості поїздки");
        Console.WriteLine("3 — Таблиця завантаженості водіїв");
        Console.WriteLine("4 — Додати вартість поїздки");
        Console.WriteLine("5 — Показати всі значення");
        Console.WriteLine("6 — Найдорожча поїздка");
        Console.WriteLine("7 — Дослід із параметрами");
        Console.WriteLine("8 — Видалити значення");
        Console.WriteLine("9 — Показати статистику");
        Console.WriteLine("10 — Додати поїздку");
        Console.WriteLine("11 — Показати всі поїздки");
        Console.WriteLine("12 — Додати тестові поїздки");
        Console.WriteLine("0 — Вихід");
        Console.Write("Ваш вибір: ");
    }

    static void Pause()
    {
        Console.WriteLine("\nНатисніть будь-яку клавішу...");
        Console.ReadKey(true);
        Console.Clear();
    }

    static void ShowAbout()
    {
        Console.WriteLine("Варіант №13 — Служба таксі");
        Console.WriteLine("Головна сутність: Поїздка");
        Console.WriteLine("1. Номер — int");
        Console.WriteLine("2. Водій — string");
        Console.WriteLine("3. Дата й час — DateTime");
        Console.WriteLine("4. Адреса подачі — string");
        Console.WriteLine("5. Адреса призначення — string");
        Console.WriteLine("6. Відстань — double");
        Console.WriteLine("7. Тариф за км — double");
        Console.WriteLine("8. Код способу оплати — int");
        Console.WriteLine("Підсумок: виторг водія за зміну.");
    }

    static double CalculateRideCost(double distance, double rate)
    {
        return distance * rate;
    }

    static void ShowFareTable()
    {
        double step = ReadDouble("Введіть крок (0.1–0.5): ", 0.1, 0.5);
        PrintFareTable(1, 5, step);
    }

    static void PrintFareTable(double start, double end, double step)
    {
        Console.WriteLine("\n=== Таблиця вартості ===");
        Console.WriteLine($"{"Відстань, км",15} {"Економ, грн",15} {"Комфорт, грн",15}");
        Console.WriteLine(new string('-', 47));

        for (double km = start; km <= end + 1e-9; km += step)
        {
            double economy = CalculateRideCost(km, 15);
            double comfort = CalculateRideCost(km, 20);

            Console.WriteLine($"{km,15:F2} {economy,15:F2} {comfort,15:F2}");
        }
    }

    static void ShowDriversTable()
    {
        int drivers = ReadInt("Кількість водіїв (1–10): ", 1, 10);
        int days = ReadInt("Кількість днів (1–7): ", 1, 7);

        PrintDriversTable(drivers, days);
    }

    static void PrintDriversTable(int drivers, int days)
    {
        int grandTotal = 0;

        Console.WriteLine("\n=== Завантаженість водіїв ===");
        Console.Write($"{"Водій",-12}");

        for (int day = 1; day <= days; day++)
            Console.Write($"{"День " + day,10}");

        Console.WriteLine($"{"Разом",10}");

        for (int driver = 1; driver <= drivers; driver++)
        {
            int rowTotal = 0;

            Console.Write($"{"Водій " + driver,-12}");

            for (int day = 1; day <= days; day++)
            {
                int rides = (driver * 3 + day * 2) % 8 + 1;
                Console.Write($"{rides,10}");
                rowTotal += rides;
            }

            Console.WriteLine($"{rowTotal,10}");
            grandTotal += rowTotal;
        }

        Console.Write($"{"Разом",-12}");

        for (int day = 1; day <= days; day++)
        {
            int colTotal = 0;

            for (int driver = 1; driver <= drivers; driver++)
                colTotal += (driver * 3 + day * 2) % 8 + 1;

            Console.Write($"{colTotal,10}");
        }

        Console.WriteLine($"{grandTotal,10}");
    }

    static int ReadInt(string prompt, int min, int max)
    {
        while (true)
        {
            Console.Write(prompt);

            if (int.TryParse(Console.ReadLine(), out int value)
                && value >= min && value <= max)
            {
                return value;
            }

            Console.WriteLine($"Введіть ціле число від {min} до {max}.");
        }
    }

    static double ReadDouble(string prompt, double min, double max)
    {
        while (true)
        {
            Console.Write(prompt);

            string input = (Console.ReadLine() ?? "").Replace(',', '.');

            if (double.TryParse(input, NumberStyles.Float,
                CultureInfo.InvariantCulture, out double value)
                && value >= min && value <= max)
            {
                return value;
            }

            Console.WriteLine($"Введіть число від {min} до {max}.");
        }
    }
    static void AddValue(double[] values, ref int count,
        double newValue, int capacity)
    {
        if (count >= capacity)
        {
            Console.WriteLine("Сховище заповнене.");
            return;
        }

        values[count] = newValue;
        count++;

        Console.WriteLine("Значення успішно додано.");
        Console.WriteLine($"Кількість записів: {count}");
    }

    static void ShowValues(double[] values, int count)
    {
        if (count == 0)
        {
            Console.WriteLine("Записів поки немає.");
            return;
        }

        Console.WriteLine($"{"Номер",8} {"Вартість, грн",18}");
        Console.WriteLine(new string('-', 27));

        for (int i = 0; i < count; i++)
        {
            Console.WriteLine($"{i + 1,8} {values[i],18:F2}");
        }

        Console.WriteLine($"Усього записів: {count}");
        }
    
        static void FindMax(double[] values, int count,
        out double max, out int number)
    {
        max = 0;
        number = -1;

        if (count == 0)
            return;

        max = values[0];
        number = 1;

        for (int i = 1; i < count; i++)
        {
            if (values[i] > max)
            {
                max = values[i];
                number = i + 1;
            }
        }
    }

    static void ChangeNumber(int number)
    {
        number = 999;
    }

    static void ChangeArray(double[] values)
    {
        values[0] = 999;
    }

    static void ShowParameterExperiment()
    {
        int number = 100;
        double[] values = { 100, 200, 300 };

        Console.WriteLine($"Число до виклику: {number}");
        ChangeNumber(number);
        Console.WriteLine($"Число після виклику: {number}");

        Console.WriteLine($"Масив до виклику: {values[0]}");
        ChangeArray(values);
        Console.WriteLine($"Масив після виклику: {values[0]}");
        }
        
    static void RemoveAt(double[] values, ref int count, int index)
    {
        if (index < 0 || index >= count)
        {
            Console.WriteLine("Неправильний номер.");
            return;
        }

        for (int i = index; i < count - 1; i++)
        {
            values[i] = values[i + 1];
        }

        count--;
        values[count] = 0;

        Console.WriteLine("Значення видалено.");
        Console.WriteLine($"Залишилося записів: {count}");
    }

    // Обчислення суми та середнього значення
    static void Statistics(double[] values, int count,
        out double sum, out double average)
    {
        sum = 0;

        for (int i = 0; i < count; i++)
        {
            sum += values[i];
        }

        average = count > 0 ? sum / count : 0;
    }
    // Введення текстового значення
    static string ReadText(string prompt)
    {
        while (true)
        {
            Console.Write(prompt);
            string value = (Console.ReadLine() ?? "").Trim();

            if (value.Length >= 2)
            {
                return value;
            }

            Console.WriteLine("Введіть мінімум два символи.");
        }
    }

    // Введення дати й часу поїздки
    static DateTime ReadDate(string prompt)
    {
        while (true)
        {
            Console.Write(prompt);
            string input = Console.ReadLine() ?? "";

            if (DateTime.TryParseExact(
                input,
                "dd.MM.yyyy HH:mm",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out DateTime date)
                && date <= DateTime.Now)
            {
                return date;
            }

            Console.WriteLine("Некоректна дата або час.");
            Console.WriteLine("Формат: дд.мм.рррр гг:хх");
        }
    }
    // Додавання нової поїздки
    static void AddRide(int[] ids, string[] drivers,
        DateTime[] dates, string[] pickupAddresses,
        string[] destinationAddresses, double[] distances,
        double[] rates, int[] paymentIds,
        ref int rideCount, ref int nextId)
    {
        if (rideCount >= ids.Length)
        {
            Console.WriteLine("Сховище заповнене.");
            return;
        }

        string driver = ReadText("Водій: ");

        DateTime date = ReadDate("Дата й час (дд.мм.рррр гг:хх): ");

        string pickup = ReadText("Адреса подачі: ");
        string destination = ReadText("Адреса призначення: ");

        double distance = ReadDouble("Відстань, км: ", 0.1, 1000);
        double rate = ReadDouble("Тариф за км, грн: ", 1, 1000);

        int payment = ReadInt(
            "Спосіб оплати (1 — готівка, 2 — картка, 3 — онлайн): ",
            1, 3);

        ids[rideCount] = nextId;
        drivers[rideCount] = driver;
        dates[rideCount] = date;
        pickupAddresses[rideCount] = pickup;
        destinationAddresses[rideCount] = destination;
        distances[rideCount] = distance;
        rates[rideCount] = rate;
        paymentIds[rideCount] = payment;

        rideCount++;
        nextId++;

        Console.WriteLine($"Поїздку №{nextId - 1} додано.");
        Console.WriteLine($"Вартість: {CalculateRideCost(distance, rate):F2} грн");
    }
    // Виведення всіх поїздок
    static void ShowRides(int[] ids, string[] drivers,
        DateTime[] dates, string[] pickupAddresses,
        string[] destinationAddresses, double[] distances,
        double[] rates, int[] paymentIds, int rideCount)
    {
        if (rideCount == 0)
        {
            Console.WriteLine("Поїздок поки немає.");
            return;
        }

        Console.WriteLine("\n=== Список поїздок ===");

        Console.WriteLine(
            $"{"№",4} {"Водій",-20} {"Дата й час",-18} " +
            $"{"Подача",-25} {"Призначення",-25} " +
            $"{"Км",8} {"Тариф",8} {"Оплата",8} {"Сума",10}");

        Console.WriteLine(new string('-', 134));

        for (int i = 0; i < rideCount; i++)
        {
            double cost = CalculateRideCost(distances[i], rates[i]);

            Console.WriteLine(
                $"{ids[i],4} {drivers[i],-20} " +
                $"{dates[i]:dd.MM.yyyy HH:mm}   " +
                $"{pickupAddresses[i],-25} " +
                $"{destinationAddresses[i],-25} " +
                $"{distances[i],8:F2} {rates[i],8:F2} " +
                $"{paymentIds[i],8} {cost,10:F2}");
        }

        Console.WriteLine($"\nУсього поїздок: {rideCount}");
    }
    // Заповнення сховища тестовими поїздками
    static void FillTestRides(int[] ids, string[] drivers,
        DateTime[] dates, string[] pickupAddresses,
        string[] destinationAddresses, double[] distances,
        double[] rates, int[] paymentIds,
        ref int rideCount, ref int nextId)
    {
        if (ids.Length - rideCount < 6)
        {
            Console.WriteLine("Недостатньо вільного місця.");
            return;
        }

        string[] testDrivers =
        {
            "Коваль Іван",
            "Петренко Олег",
            "Коваль Іван",
            "Мельник Андрій",
            "Петренко Олег",
            "Мельник Андрій"
        };

        string[] testPickup =
        {
            "вул. Кошицька, 10",
            "вул. Собранецька, 15",
            "пл. Корятовича, 5",
            "вул. Минайська, 20",
            "вул. Швабська, 12",
            "вул. Гагаріна, 8"
        };

        string[] testDestination =
        {
            "вул. Заньковецької, 4",
            "Залізничний вокзал",
            "вул. Капушанська, 18",
            "Боздоський парк",
            "пл. Театральна, 2",
            "вул. Кошицька, 10"
        };

        double[] testDistances = { 5, 8, 3, 12, 6, 10 };
        double[] testRates = { 15, 20, 15, 18, 20, 18 };
        int[] testPayments = { 1, 2, 3, 1, 2, 3 };

        DateTime testDate = DateTime.Today.AddDays(-1);

        for (int i = 0; i < 6; i++)
        {
            ids[rideCount] = nextId;
            drivers[rideCount] = testDrivers[i];
            dates[rideCount] = testDate.AddHours(8 + i);
            pickupAddresses[rideCount] = testPickup[i];
            destinationAddresses[rideCount] = testDestination[i];
            distances[rideCount] = testDistances[i];
            rates[rideCount] = testRates[i];
            paymentIds[rideCount] = testPayments[i];

            rideCount++;
            nextId++;
        }

        Console.WriteLine("Додано 6 тестових поїздок.");
    }
}
