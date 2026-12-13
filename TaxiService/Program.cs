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
