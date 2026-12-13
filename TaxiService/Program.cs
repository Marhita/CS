using System;
using System.Text;
using System.Globalization;

class Program
{
    static void Main()
    {
        Console.OutputEncoding = Encoding.UTF8;
        bool running = true;

        while (running)
        {
            ShowMenu();

            string choice = Console.ReadLine() ?? "";

            switch (choice)
            {
                case "1":
                    case "1":
                     ShowAbout();
                       break;
                    break;

                case "2":
                    Console.Write("Введіть крок від 0.1 до 0.5 км: ");
                    string input = (Console.ReadLine() ?? "").Replace(',', '.');

                    if (!double.TryParse(input, NumberStyles.Float,
                        CultureInfo.InvariantCulture, out double step)
                        || !(step >= 0.1 && step <= 0.5))
                    {
                        Console.WriteLine("Некоректний крок.");
                        break;
                    }

                    Console.WriteLine("\n=== Таблиця вартості ===");
                    Console.WriteLine($"{"Відстань, км",15} {"Економ, грн",15} {"Комфорт, грн",15}");
                    Console.WriteLine(new string('-', 47));

                    for (double km = 1; km <= 5 + 1e-9; km += step)
                    {
                       double economy = CalculateRideCost(km, 15);
                       double comfort = CalculateRideCost(km, 20);

                        Console.WriteLine($"{km,15:F2} {economy,15:F2} {comfort,15:F2}");
                    }
                    break;

              case "3":
{
    Console.Write("Кількість водіїв (1–10): ");
    if (!int.TryParse(Console.ReadLine(), out int drivers)
        || drivers < 1 || drivers > 10)
    {
        Console.WriteLine("Некоректна кількість водіїв.");
        break;
    }

    Console.Write("Кількість днів (1–7): ");
    if (!int.TryParse(Console.ReadLine(), out int days)
        || days < 1 || days > 7)
    {
        Console.WriteLine("Некоректна кількість днів.");
        break;
    }

    int grandTotal = 0;

    Console.WriteLine("\n=== Завантаженість водіїв ===");
    Console.Write($"{"Водій",-12}");

    for (int day = 1; day <= days; day++)
    {
        Console.Write($"{"День " + day,10}");
    }

    Console.WriteLine($"{"Разом",10}");

    // Виведення кількості поїздок кожного водія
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

    // Підсумки за кожен день
    Console.Write($"{"Разом",-12}");

    for (int day = 1; day <= days; day++)
    {
        int colTotal = 0;

        for (int driver = 1; driver <= drivers; driver++)
        {
            colTotal += (driver * 3 + day * 2) % 8 + 1;
        }

        Console.Write($"{colTotal,10}");
    }

    Console.WriteLine($"{grandTotal,10}");
    break;
}

                case "0":
                    running = false;
                    break;

                default:
                    Console.WriteLine("Немає такого пункту.");
                    break;
            }

            if (running)
            {
                Pause();
            }
        }
    }    static void ShowMenu()
    {
        Console.WriteLine("=== Служба таксі ===");
        Console.WriteLine("1 — Про програму");
        Console.WriteLine("2 — Таблиця вартості поїздки");
        Console.WriteLine("3 — Таблиця завантаженості водіїв");
        Console.WriteLine("0 — Вихід");
        Console.Write("Ваш вибір: ");
    }

    static void Pause()
    {
        Console.WriteLine("\nНатисніть будь-яку клавішу...");
        Console.ReadKey(true);
        Console.Clear();
        static void ShowAbout()
    {
        Console.WriteLine("Варіант №13 — Служба таксі");
        Console.WriteLine("Головна сутність: Поїздка");
        Console.WriteLine("Поля сутності:");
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
}
