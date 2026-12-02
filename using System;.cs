using System;

class Program
{
    const int Capacity = 100;
    static int[] rideIds = new int[Capacity];
    static string[] rideRoutes = new string[Capacity];
    static int[] rideCategoryIds = new int[Capacity];
    static int[] rideDistances = new int[Capacity];
    static int[] rideFares = new int[Capacity];
    static DateTime[] rideDates = new DateTime[Capacity];
    static int rideCount = 0;
    static int nextRideId = 1;

    static string ReadText(string prompt)
    {
        while (true)
        {
            Console.Write(prompt);
            string? input = Console.ReadLine();
            if (!string.IsNullOrWhiteSpace(input))
                return input.Trim();
            Console.WriteLine("Поле не може бути порожнім.");
        }
    }

    static int ReadInt(string prompt, int min, int max)
    {
        while (true)
        {
            Console.Write(prompt);
            if (int.TryParse(Console.ReadLine(), out int val) && val >= min && val <= max)
                return val;
            Console.WriteLine($"Введіть ціле число в межах від {min} до {max}.");
        }
    }

    static DateTime ReadDate(string prompt)
    {
        while (true)
        {
            Console.Write(prompt);
            if (DateTime.TryParse(Console.ReadLine(), out DateTime dt))
                return dt;
            Console.WriteLine("Невірний формат дати (приклад: 2026-03-15 або 15.03.2026).");
        }
    }

    static void AddRide()
    {
        if (rideCount >= Capacity)
        {
            Console.WriteLine("Сховище поїздок заповнене.");
            return;
        }

        string route = ReadText("Маршрут (наприклад, Центр - Вокзал): ");
        int catId = ReadInt("Код категорії тарифу (ціле число): ", 1, 1000);
        int km = ReadInt("Дистанція (км): ", 1, 5000);
        int fare = ReadInt("Вартість поїздки (грн): ", 1, 1000000);
        DateTime dt = ReadDate("Дата поїздки (рррр-мм-дд): ");

        rideIds[rideCount] = nextRideId;
        rideRoutes[rideCount] = route;
        rideCategoryIds[rideCount] = catId;
        rideDistances[rideCount] = km;
        rideFares[rideCount] = fare;
        rideDates[rideCount] = dt;
        rideCount++;
        nextRideId++;
        Console.WriteLine("Поїздку додано.");
    }

    static void ShowRides()
    {
        Console.WriteLine("\n=== Журнал поїздок таксі ===");
        if (rideCount == 0)
        {
            Console.WriteLine("Записів немає.");
            return;
        }

        for (int i = 0; i < rideCount; i++)
        {
            Console.WriteLine(
                $"{i + 1}. [ID {rideIds[i]}] {rideRoutes[i]} | Код категорії: {rideCategoryIds[i]} | " +
                $"{rideDistances[i]} км | Сума: {rideFares[i]} грн | Дата: {rideDates[i]:yyyy-MM-dd}");
        }
    }

    static void SearchRide()
    {
        if (rideCount == 0)
        {
            Console.WriteLine("Записів немає.");
            return;
        }

        string query = ReadText("Введіть маршрут або частину назви: ").ToLower();
        bool found = false;
        for (int i = 0; i < rideCount; i++)
        {
            if (rideRoutes[i].ToLower().Contains(query))
            {
                Console.WriteLine(
                    $"[ID {rideIds[i]}] {rideRoutes[i]} | Код категорії: {rideCategoryIds[i]} | " +
                    $"{rideDistances[i]} км | Сума: {rideFares[i]} грн | Дата: {rideDates[i]:yyyy-MM-dd}");
                found = true;
            }
        }
        if (!found)
            Console.WriteLine("Нічого не знайдено.");
    }

    static void EditRide()
    {
        if (rideCount == 0)
        {
            Console.WriteLine("Записів немає.");
            return;
        }

        ShowRides();
        int num = ReadInt("Оберіть номер поїздки для зміни (0 — скасувати): ", 0, rideCount);
        if (num == 0)
            return;

        int idx = num - 1;
        rideRoutes[idx] = ReadText("Новий маршрут: ");
        rideCategoryIds[idx] = ReadInt("Новий код категорії тарифу: ", 1, 1000);
        rideDistances[idx] = ReadInt("Нова дистанція (км): ", 1, 5000);
        rideFares[idx] = ReadInt("Нова вартість (грн): ", 1, 1000000);
        rideDates[idx] = ReadDate("Нова дата (рррр-мм-дд): ");
        Console.WriteLine("Поїздку оновлено.");
    }

    static void DeleteRide()
    {
        if (rideCount == 0)
        {
            Console.WriteLine("Записів немає.");
            return;
        }

        ShowRides();
        int num = ReadInt("Оберіть номер поїздки для видалення (0 — скасувати): ", 0, rideCount);
        if (num == 0)
            return;

        int idx = num - 1;
        for (int i = idx; i < rideCount - 1; i++)
        {
            rideIds[i] = rideIds[i + 1];
            rideRoutes[i] = rideRoutes[i + 1];
            rideCategoryIds[i] = rideCategoryIds[i + 1];
            rideDistances[i] = rideDistances[i + 1];
            rideFares[i] = rideFares[i + 1];
            rideDates[i] = rideDates[i + 1];
        }
        rideCount--;
        Console.WriteLine("Поїздку видалено.");
    }

    static void SeedInitialData()
    {
        rideIds[0] = 1; rideRoutes[0] = "Центр - Вокзал"; rideCategoryIds[0] = 1; rideDistances[0] = 6; rideFares[0] = 140; rideDates[0] = new DateTime(2026, 1, 12);
        rideIds[1] = 2; rideRoutes[1] = "Аеропорт - Готель"; rideCategoryIds[1] = 2; rideDistances[1] = 18; rideFares[1] = 420; rideDates[1] = new DateTime(2026, 2, 8);
        rideIds[2] = 3; rideRoutes[2] = "Офіс - Банк"; rideCategoryIds[2] = 3; rideDistances[2] = 10; rideFares[2] = 550; rideDates[2] = new DateTime(2026, 2, 24);
        rideCount = 3;
        nextRideId = 4;
    }

    static void Main()
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        SeedInitialData();

        while (true)
        {
            Console.WriteLine("\n=== ТАКСІ — ГОЛОВНЕ МЕНЮ ===");
            Console.WriteLine("1. Додати поїздку");
            Console.WriteLine("2. Переглянути поїздки");
            Console.WriteLine("3. Пошук поїздки");
            Console.WriteLine("4. Змінити поїздку");
            Console.WriteLine("5. Видалити поїздку");
            Console.WriteLine("0. Вихід");

            int choice = ReadInt("Оберіть пункт: ", 0, 5);

            switch (choice)
            {
                case 1: AddRide(); break;
                case 2: ShowRides(); break;
                case 3: SearchRide(); break;
                case 4: EditRide(); break;
                case 5: DeleteRide(); break;
                case 0: return;
            }
        }
    }
}