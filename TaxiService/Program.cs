using System;
using System.Text;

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
                    break;

                case "2":
                    Console.WriteLine("Поки не зроблено.");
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
