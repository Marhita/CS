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
            Console.WriteLine("=== Служба таксі ===");
            Console.WriteLine("1 — Про програму");
            Console.WriteLine("2 — Таблиця вартості поїздки");
            Console.WriteLine("3 — Таблиця завантаженості водіїв");
            Console.WriteLine("0 — Вихід");
            Console.Write("Ваш вибір: ");

            string choice = Console.ReadLine() ?? "";

            switch (choice)
            {
                case "1":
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
                        double economy = km * 15;
                        double comfort = km * 20;

                        Console.WriteLine($"{km,15:F2} {economy,15:F2} {comfort,15:F2}");
                    }
                    break;

                case "3":
                    Console.WriteLine("Поки не зроблено.");
                    break;

                case "0":
                    running = false;
                    break;

                default:
                    Console.WriteLine("Немає такого пункту.");
                    break;
            }

            if (running)
            {
                Console.WriteLine("\nНатисніть будь-яку клавішу...");
                Console.ReadKey(true);
                Console.Clear();
            }
        }
    }
}
