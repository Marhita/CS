using System;
using System.IO;
using System.Text;
using System.Globalization;

class Program
{
    const int CatCapacity = 20;
    static int[] catIds = new int[CatCapacity];
    static string[] catNames = new string[CatCapacity];
    static bool[] catActive = new bool[CatCapacity];
    static int catCount = 0;
    static int nextCatId = 1;

    // Перевіряємо, що UTF-16 не містить непарних сурогатів.
    static bool IsWellFormedText(string value)
    {
        for (int i = 0; i < value.Length; i++)
        {
            if (char.IsHighSurrogate(value[i]))
            {
                if (i + 1 >= value.Length || !char.IsLowSurrogate(value[i + 1]))
                    return false;
                i++;
            }
            else if (char.IsLowSurrogate(value[i])) return false;
        }
        return true;
    }

    // Нормалізація: Unicode NFC, крайні та внутрішні пробіли.
    static string Normalize(string input)
    {
        // Некоректний UTF-16 залишаємо для відхилення валідатором.
        if (!IsWellFormedText(input)) return input;
        input = input.Normalize(NormalizationForm.FormC);
        StringBuilder result = new StringBuilder();
        bool space = false;
        foreach (char c in input)
        {
            if (char.IsWhiteSpace(c))
            {
                if (result.Length > 0) space = true;
            }
            else
            {
                if (space) result.Append(' ');
                result.Append(c);
                space = false;
            }
        }
        return result.ToString();
    }

    // Фіксована ширина стовпця: обрізання з трьома крапками.
    static string Fit(string value, int width)
    {
        if (width <= 0) return "";
        if (value.Length <= width) return value.PadRight(width);
        if (width <= 3) return new string('.', width);
        int length = width - 3;
        // Не розриваємо сурогатну пару на межі обрізання.
        if (length > 0 && char.IsHighSurrogate(value[length - 1]) && char.IsLowSurrogate(value[length]))
            length--;
        return value.Substring(0, length).PadRight(width - 3) + "...";
    }

    static bool IsValidText(string value, bool driverName)
    {
        if (!IsWellFormedText(value)) return false;
        value = value.Normalize(NormalizationForm.FormC);
        if (value.Length < 2) return false;
        // Забороняємо невидимі форматувальні символи також у ручному введенні.
        foreach (Rune rune in value.EnumerateRunes())
            if (Rune.GetUnicodeCategory(rune) == UnicodeCategory.Format) return false;
        int letters = 0;
        foreach (char c in value)
        {
            if (char.IsControl(c)) return false;
            if (char.IsLetter(c)) letters++;
            else if (driverName && c != ' ' && c != '-' && c != '.' &&
                c != '\'' && c != '’' && c != 'ʼ') return false;
        }
        return !driverName || letters >= 2;
    }

    // Різні форми апострофа еквівалентні під час пошуку, але не змінюють запис.
    static string SearchKey(string value)
    {
        return Normalize(value).Replace('’', '\'').Replace('ʼ', '\'').Replace('‘', '\'');
    }

    static bool TextMatches(string value, string query, bool prefix)
    {
        if (!IsWellFormedText(value) || !IsWellFormedText(query)) return false;
        value = SearchKey(value);
        query = SearchKey(query);
        if (query.Length == 0) return false;
        return prefix ? value.StartsWith(query, StringComparison.OrdinalIgnoreCase)
            : value.Contains(query, StringComparison.OrdinalIgnoreCase);
    }

    static bool SameDriver(string first, string second)
    {
        return string.Equals(SearchKey(first), SearchKey(second),
            StringComparison.OrdinalIgnoreCase);
    }

    static void PrintRideHeader()
    {
        Console.WriteLine($"{"№",6} {Fit("Водій",20)} {Fit("Дата й час",18)} " +
            $"{Fit("Подача",22)} {Fit("Призначення",22)} " +
            $"{"Км",9} {"Тариф",9} {Fit("Оплата",16)} {"Сума",12}");
        Console.WriteLine(new string('-', 142));
    }

    static void PrintRideRow(int id, string driver, DateTime date,
        string pickup, string destination, double distance, double rate, int payment)
    {
        Console.WriteLine($"{id,6} {Fit(driver,20)} {Fit(date.ToString("dd.MM.yyyy HH:mm"),18)} " +
            $"{Fit(pickup,22)} {Fit(destination,22)} " +
            $"{distance,9:F2} {rate,9:F2} {Fit(CategoryName(payment),16)} " +
            $"{CalculateRideCost(distance,rate),12:F2}");
    }

    // Пошук за всіма текстовими полями або діапазоном відстані.
    static void SearchRides(int[] ids, string[] drivers,
        DateTime[] dates, string[] pickupAddresses,
        string[] destinationAddresses, double[] distances,
        double[] rates, int[] paymentIds, int rideCount)
    {
        if (rideCount == 0)
        {
            Console.WriteLine("Поїздок поки немає.");
            return;
        }
        Console.WriteLine("1 — Пошук за частиною тексту");
        Console.WriteLine("2 — Пошук за відстанню");
        Console.WriteLine("3 — Пошук за початком тексту (StartsWith)");
        int mode = ReadInt("Ваш вибір: ", 1, 3);
        string query = "";
        double min = 0, max = 0;
        if (mode == 2)
        {
            min = ReadDouble("Відстань від: ", 0, 1000);
            max = ReadDouble("Відстань до: ", 0, 1000);
            if (min > max)
            {
                Console.WriteLine("Некоректний діапазон.");
                return;
            }
        }
        else
        {
            while (query.Length == 0)
            {
                Console.Write("Введіть текст для пошуку: ");
                query = Normalize(Console.ReadLine() ?? "");
                if (query.Length == 0) Console.WriteLine("Пошук не може бути порожнім.");
            }
        }
        int found = 0;
        for (int i = 0; i < rideCount; i++)
        {
            string fields = "";
            if (mode != 2)
            {
                if (TextMatches(drivers[i], query, mode == 3)) fields += "Водій; ";
                if (TextMatches(pickupAddresses[i], query, mode == 3)) fields += "Адреса подачі; ";
                if (TextMatches(destinationAddresses[i], query, mode == 3)) fields += "Адреса призначення; ";
            }
            bool match = mode == 2 ? distances[i] >= min && distances[i] <= max : fields.Length > 0;
            if (!match) continue;
            if (found == 0) PrintRideHeader();
            PrintRideRow(ids[i], drivers[i], dates[i], pickupAddresses[i],
                destinationAddresses[i], distances[i], rates[i], paymentIds[i]);
            if (mode != 2) Console.WriteLine("      Збіг у полях: " + fields.TrimEnd(' ', ';'));
            found++;
        }
        if (found == 0) Console.WriteLine("Нічого не знайдено.");
        else Console.WriteLine($"Знайдено поїздок: {found}");
    }

    // Лінійний пошук індексу запису за його номером
    static int FindRideIndex(int[] ids, int rideCount, int id)
    {
        for (int i = 0; i < rideCount; i++)
        {
            if (ids[i] == id)
                return i;
        }

        return -1;
    }

    // Порожнє введення залишає попередній текст
    static string EditText(string prompt, string current, bool driverName = false)
    {
        while (true)
        {
            Console.Write($"{prompt} [{current}]: ");
            string input = Normalize(Console.ReadLine() ?? "");

            if (input.Length == 0)
                return current;

            if (IsValidText(input, driverName))
                return input;

            Console.WriteLine(driverName ? "Ім’я повинно містити щонайменше дві літери, без цифр." : "Введіть мінімум два допустимі символи.");
        }
    }

    static DateTime EditDate(string prompt, DateTime current)
    {
        while (true)
        {
            Console.Write($"{prompt} [{current:dd.MM.yyyy HH:mm}]: ");
            string input = (Console.ReadLine() ?? "").Trim();

            if (input.Length == 0)
                return current;

            if (DateTime.TryParseExact(input, "dd.MM.yyyy HH:mm",
                CultureInfo.InvariantCulture, DateTimeStyles.None,
                out DateTime value) && value <= DateTime.Now)
                return value;

            Console.WriteLine("Некоректна дата або час. Формат: дд.мм.рррр гг:хх.");
        }
    }

    static double EditDouble(string prompt, double current,
        double min, double max)
    {
        while (true)
        {
            Console.Write($"{prompt} [{current}]: ");
            string input = (Console.ReadLine() ?? "").Trim();

            if (input.Length == 0)
                return current;

            input = input.Replace(',', '.');

            if (double.TryParse(input, NumberStyles.Float,
                CultureInfo.InvariantCulture, out double value)
                && value >= min && value <= max)
                return value;

            Console.WriteLine($"Введіть число від {min} до {max}.");
        }
    }

    static int EditInt(string prompt, int current, int min, int max)
    {
        while (true)
        {
            Console.Write($"{prompt} [{current}]: ");
            string input = (Console.ReadLine() ?? "").Trim();

            if (input.Length == 0)
                return current;

            if (int.TryParse(input, out int value)
                && value >= min && value <= max)
                return value;

            Console.WriteLine($"Введіть ціле число від {min} до {max}.");
        }
    }

    // Редагування всіх полів, крім незмінного номера
    static void EditRide(int currentUser, int[] ids, string[] drivers,
        DateTime[] dates, string[] pickupAddresses,
        string[] destinationAddresses, double[] distances,
        double[] rates, int[] paymentIds, int rideCount)
    {
        if (!RequireAdmin(currentUser)) return;
        if (rideCount == 0)
        {
            Console.WriteLine("Поїздок поки немає.");
            return;
        }

        int id = ReadInt("Номер поїздки: ", 1, int.MaxValue);
        int index = FindRideIndex(ids, rideCount, id);

        if (index == -1)
        {
            Console.WriteLine("Поїздку не знайдено.");
            return;
        }

        Console.WriteLine($"Редагування поїздки №{id}.");
        Console.WriteLine("Натисніть Enter, щоб залишити поле без змін.");

        drivers[index] = EditText("Водій", drivers[index], true);
        dates[index] = EditDate("Дата й час", dates[index]);
        pickupAddresses[index] = EditText("Адреса подачі", pickupAddresses[index]);
        destinationAddresses[index] = EditText("Адреса призначення", destinationAddresses[index]);
        distances[index] = EditDouble("Відстань, км", distances[index], 0.1, 1000);
        rates[index] = EditDouble("Тариф за км, грн", rates[index], 1, 1000);
        paymentIds[index] = EditPayment(paymentIds[index]);

        dirty = true;
        Console.WriteLine($"Поїздку №{id} змінено.");
        Console.WriteLine($"Вартість: {CalculateRideCost(distances[index], rates[index]):F2} грн");
    }

    // Видалення поїздки за номером зі зсувом усіх масивів
    static void DeleteRide(int currentUser, int[] ids, string[] drivers,
        DateTime[] dates, string[] pickupAddresses,
        string[] destinationAddresses, double[] distances,
        double[] rates, int[] paymentIds, ref int rideCount)
    {
        if (!RequireAdmin(currentUser)) return;
        if (rideCount == 0)
        {
            Console.WriteLine("Поїздок поки немає.");
            return;
        }

        int id = ReadInt("Номер поїздки для видалення: ", 1, int.MaxValue);
        int index = FindRideIndex(ids, rideCount, id);

        if (index == -1)
        {
            Console.WriteLine("Поїздку не знайдено.");
            return;
        }

        Console.WriteLine($"Поїздка №{id}: {drivers[index]}, {dates[index]:dd.MM.yyyy HH:mm}");
        Console.Write("Видалити поїздку? (так/ні): ");
        string answer = (Console.ReadLine() ?? "").Trim();
        if (!answer.Equals("так", StringComparison.OrdinalIgnoreCase))
        {
            Console.WriteLine("Видалення скасовано.");
            return;
        }

        // Зсуваємо всі поля синхронно, щоб зберегти цілісність записів.
        for (int i = index; i < rideCount - 1; i++)
        {
            ids[i] = ids[i + 1];
            drivers[i] = drivers[i + 1];
            dates[i] = dates[i + 1];
            pickupAddresses[i] = pickupAddresses[i + 1];
            destinationAddresses[i] = destinationAddresses[i + 1];
            distances[i] = distances[i + 1];
            rates[i] = rates[i + 1];
            paymentIds[i] = paymentIds[i + 1];
        }

        rideCount--;
        // Очищаємо звільнену комірку кожного масиву.
        ids[rideCount] = 0;
        drivers[rideCount] = "";
        dates[rideCount] = default;
        pickupAddresses[rideCount] = "";
        destinationAddresses[rideCount] = "";
        distances[rideCount] = 0;
        rates[rideCount] = 0;
        paymentIds[rideCount] = 0;

        dirty = true;
        Console.WriteLine($"Поїздку №{id} видалено. Залишилося записів: {rideCount}.");
    }

    // Підсумки: один прохід по записах, без LINQ і колекцій.
    static void CalculateRideSummary(int[] ids, string[] drivers,
        DateTime[] dates, double[] distances, double[] rates, int rideCount,
        DateTime shiftStart, DateTime shiftEnd,
        out int count, out double totalRevenue,
        out double minDistance, out int minId,
        out double maxDistance, out int maxId, out double averageDistance,
        out string[] shiftDrivers, out double[] shiftRevenue,
        out int driverCount, out double shiftTotal)
    {
        count = rideCount;
        totalRevenue = 0;
        minDistance = count > 0 ? distances[0] : 0;
        maxDistance = minDistance;
        minId = count > 0 ? ids[0] : -1;
        maxId = minId;
        double sumDistance = 0;
        shiftDrivers = new string[ids.Length];
        shiftRevenue = new double[ids.Length];
        driverCount = 0;
        shiftTotal = 0;

        for (int i = 0; i < count; i++)
        {
            double cost = CalculateRideCost(distances[i], rates[i]);
            totalRevenue += cost;
            sumDistance += distances[i];

            if (distances[i] < minDistance)
            {
                minDistance = distances[i];
                minId = ids[i];
            }
            if (distances[i] > maxDistance)
            {
                maxDistance = distances[i];
                maxId = ids[i];
            }

            if (dates[i] >= shiftStart && dates[i] < shiftEnd)
            {
                // Шукаємо водія лише серед уже накопичених підсумків.
                int group = 0;
                while (group < driverCount &&
                    !SameDriver(shiftDrivers[group], drivers[i]))
                    group++;

                if (group == driverCount)
                {
                    shiftDrivers[group] = drivers[i];
                    driverCount++;
                }

                shiftRevenue[group] += cost;
                shiftTotal += cost;
            }
        }

        averageDistance = count > 0 ? sumDistance / count : 0;
    }

    static void ShowRideSummary(int[] ids, string[] drivers,
        DateTime[] dates, double[] distances, double[] rates, int rideCount)
    {
        if (rideCount == 0)
        {
            Console.WriteLine("Поїздок поки немає. Підсумки відсутні.");
            return;
        }

        DateTime start = ReadDate("Початок зміни (дд.мм.рррр гг:хх): ");
        DateTime end = ReadDate("Кінець зміни (дд.мм.рррр гг:хх): ");
        if (end <= start)
        {
            Console.WriteLine("Некоректний період зміни.");
            return;
        }

        CalculateRideSummary(ids, drivers, dates, distances, rates,
            rideCount, start, end,
            out int count, out double totalRevenue,
            out double minDistance, out int minId,
            out double maxDistance, out int maxId, out double averageDistance,
            out string[] shiftDrivers, out double[] shiftRevenue,
            out int driverCount, out double shiftTotal);

        Console.WriteLine("\n=== Підсумки всіх поїздок ===");
        Console.WriteLine($"Кількість поїздок: {count}");
        Console.WriteLine($"Загальний виторг: {totalRevenue:F2} грн");
        Console.WriteLine($"Мінімальна відстань: {minDistance:F2} км (№{minId})");
        Console.WriteLine($"Максимальна відстань: {maxDistance:F2} км (№{maxId})");
        Console.WriteLine($"Середня відстань: {averageDistance:F2} км");

        Console.WriteLine("\n=== Виторг кожного водія за вибрану зміну ===");
        if (driverCount == 0)
            Console.WriteLine("За цю зміну поїздок немає.");
        else
        {
            for (int i = 0; i < driverCount; i++)
                Console.WriteLine($"{Fit(shiftDrivers[i],25)} {shiftRevenue[i],12:F2} грн");
            Console.WriteLine($"Разом за зміну: {shiftTotal:F2} грн");
        }
    }

    // Навчальна сутність «Користувач» (фіксовані паралельні масиви).
    const int UserCapacity = 100;
    const string AdminRole = "адміністратор";
    const string UserRole = "користувач";
    static int[] userIds = new int[UserCapacity];
    static string[] logins = new string[UserCapacity];
    static int[] hashes = new int[UserCapacity];
    static string[] fullNames = new string[UserCapacity];
    static string[] roles = new string[UserCapacity];
    static bool[] userActive = new bool[UserCapacity];
    static int userCount = 0;
    static int nextUserId = 1;

    // Навчальний відбиток, НЕ криптографічний захист.
    static int PasswordHash(string password)
    {
        int hash = 7;
        unchecked
        {
            for (int i = 0; i < password.Length; i++)
                hash = hash * 31 + (int)password[i];
        }
        return hash;
    }

    static string ReadPassword(string prompt)
    {
        Console.Write(prompt);
        StringBuilder password = new StringBuilder();
        while (true)
        {
            ConsoleKeyInfo key = Console.ReadKey(true);
            if (key.Key == ConsoleKey.Enter)
            {
                Console.WriteLine();
                return password.ToString();
            }
            if (key.Key == ConsoleKey.Backspace)
            {
                if (password.Length > 0)
                {
                    password.Length--;
                    Console.Write("\b \b");
                }
            }
            else if (!char.IsControl(key.KeyChar))
            {
                password.Append(key.KeyChar);
                Console.Write("*");
            }
        }
    }

    // Порівняння логінів: однакові символи Unicode та регістр.
    static bool SameLogin(string first, string second)
    {
        if (!IsWellFormedText(first) || !IsWellFormedText(second)) return false;
        return string.Equals(first.Normalize(NormalizationForm.FormC),
            second.Normalize(NormalizationForm.FormC), StringComparison.OrdinalIgnoreCase);
    }

    static int FindUser(string login)
    {
        for (int i = 0; i < userCount; i++)
            if (SameLogin(logins[i], login)) return i;
        return -1;
    }

    static bool ValidLogin(string login)
    {
        if (!IsWellFormedText(login)) return false;
        login = login.Normalize(NormalizationForm.FormC);
        if (login.Length < 3 || login.Length > 20) return false;
        foreach (Rune rune in login.EnumerateRunes())
        {
            UnicodeCategory category = Rune.GetUnicodeCategory(rune);
            if (Rune.IsWhiteSpace(rune) || category == UnicodeCategory.Control ||
                category == UnicodeCategory.Format) return false;
        }
        return true;
    }

    static void AddUser(string login, string name, string password, string role)
    {
        userIds[userCount] = nextUserId++;
        logins[userCount] = login;
        fullNames[userCount] = name;
        hashes[userCount] = PasswordHash(password);
        roles[userCount] = role;
        userActive[userCount] = true;
        userCount++;
        dirty = true;
    }

    static void InitializeUsers()
    {
        if (userCount == 0)
        {
            // Демонстраційний обліковий запис тільки для навчального проєкту.
            AddUser("admin", "Адміністратор", "admin123", AdminRole);
            Console.WriteLine("Навчальний адміністратор: admin / admin123");
        }
    }

    // Спільна перевірка нового пароля для реєстрації та зміни.
    // Відбиток і формат уже збережених паролів не змінюємо.
    static bool ValidNewPassword(string password)
    {
        if (password.Length < 4 || password.Length > 128 || !IsWellFormedText(password))
            return false;
        bool visible = false;
        foreach (Rune rune in password.EnumerateRunes())
        {
            UnicodeCategory category = Rune.GetUnicodeCategory(rune);
            if (category == UnicodeCategory.Control || category == UnicodeCategory.Format)
                return false;
            if (!Rune.IsWhiteSpace(rune)) visible = true;
        }
        return visible;
    }

    static bool ConfirmNewPassword(string password, string repeated)
    {
        return ValidNewPassword(password) && string.Equals(password, repeated, StringComparison.Ordinal);
    }

    static bool Register()
    {
        if (userCount >= UserCapacity)
        {
            Console.WriteLine("Сховище користувачів заповнене.");
            return false;
        }
        Console.Write("Логін (3–20 символів, без пробілів): ");
        string login = Console.ReadLine() ?? "";
        if (!ValidLogin(login) || FindUser(login) >= 0)
        {
            Console.WriteLine("Некоректний або вже зайнятий логін.");
            return false;
        }
        string password = ReadPassword("Пароль (4–128 символів): ");
        if (!ValidNewPassword(password))
        {
            Console.WriteLine("Некоректний пароль: потрібні 4–128 символів, не лише пробіли.");
            return false;
        }
        string repeated = ReadPassword("Повторіть пароль: ");
        if (!ConfirmNewPassword(password, repeated))
        {
            Console.WriteLine("Паролі не збігаються.");
            return false;
        }
        string name = ReadText("Прізвище та ім'я: ", true);
        AddUser(login.Normalize(NormalizationForm.FormC), name, password, UserRole);
        Console.WriteLine("Користувача створено. Тепер увійдіть.");
        return true;
    }

    static int Login()
    {
        Console.Write("Логін: ");
        string login = (Console.ReadLine() ?? "").Trim();
        string password = ReadPassword("Пароль: ");
        int index = FindUser(login);
        if (index >= 0 && userActive[index] && hashes[index] == PasswordHash(password))
            return index;
        Console.WriteLine("Неправильний логін або пароль.");
        return -1;
    }

    static int AuthenticationMenu()
    {
        while (true)
        {
            Console.WriteLine("\n=== Служба таксі: вхід ===");
            Console.WriteLine("1 — Увійти");
            Console.WriteLine("2 — Зареєструватися");
            Console.WriteLine("0 — Вихід");
            int choice = ReadInt("Ваш вибір: ", 0, 2);
            if (choice == 0) return -1;
            if (choice == 2) Register();
            else
            {
                int index = Login();
                if (index >= 0) return index;
            }
        }
    }

    static bool RequireAdmin(int user)
    {
        if (user >= 0 && user < userCount && userActive[user] && roles[user] == AdminRole)
            return true;
        Console.WriteLine("Доступ заборонено: потрібна роль адміністратора.");
        return false;
    }

    static void ChangePassword(int user)
    {
        if (user < 0 || user >= userCount || !userActive[user]) return;
        string oldPassword = ReadPassword("Поточний пароль: ");
        if (PasswordHash(oldPassword) != hashes[user])
        {
            Console.WriteLine("Неправильний поточний пароль.");
            return;
        }
        string newPassword = ReadPassword("Новий пароль: ");
        string repeat = ReadPassword("Повторіть новий пароль: ");
        if (!ConfirmNewPassword(newPassword, repeat))
        {
            Console.WriteLine("Паролі не збігаються або новий пароль некоректний (4–128 символів).");
            return;
        }
        hashes[user] = PasswordHash(newPassword);
        dirty = true;
        Console.WriteLine("Пароль змінено.");
    }

    // EnumerateRunes об'єднує сурогатну пару в одну кодову позицію Unicode.
    static void ShowEncodingExperiment()
    {
        Console.Write("Введіть текст (латиниця, кирилиця, емодзі): ");
        string value = Console.ReadLine() ?? "";
        Console.WriteLine($"{Fit("Символ",12)} {"Unicode",12} {"UTF-8, байт",14}");
        int count = 0;
        foreach (Rune rune in value.EnumerateRunes())
        {
            Console.WriteLine($"{Fit(rune.ToString(),12)} {rune.Value,12} {rune.Utf8SequenceLength,14}");
            count++;
        }
        Console.WriteLine($"Кодових позицій: {count}");
        Console.WriteLine($"Одиниць UTF-16 (Length): {value.Length}");
        Console.WriteLine($"Байтів UTF-8: {Encoding.UTF8.GetByteCount(value)}");
    }

    // Лабораторна 15. Три текстові файли UTF-8 у папці data.
    // Перший рядок — наступний номер; решта — записи з табуляцією між полями.
    const string DataFolder = "data";
    static bool dirty = false;
    static readonly CultureInfo FileCulture = CultureInfo.InvariantCulture;
    const string FileDateFormat = "yyyy-MM-dd HH:mm";

    // Екранування тексту, щоб табуляція, лапки та інші символи не ламали формат.
    static string EncodeField(string value) => Uri.EscapeDataString(value);
    static string DecodeField(string value) => Uri.UnescapeDataString(value);
    static string FileNumber(double value) => value.ToString("R", FileCulture);
    static bool ParseFileInt(string text, out int value) =>
        int.TryParse(text, NumberStyles.Integer, FileCulture, out value);
    static bool ParseFileDouble(string text, double min, double max, out double value) =>
        double.TryParse(text, NumberStyles.Float, FileCulture, out value) &&
        double.IsFinite(value) && value >= min && value <= max;

    static bool AskYes(string prompt)
    {
        Console.Write(prompt + " (так/ні): ");
        return string.Equals((Console.ReadLine() ?? "").Trim(), "так", StringComparison.OrdinalIgnoreCase);
    }

    static bool SaveData(int[] ids, string[] drivers, DateTime[] dates,
        string[] pickups, string[] destinations, double[] distances, double[] rates,
        int[] paymentIds, int rideCount, int nextId)
    {
        string cp = Path.Combine(DataFolder, "payments.txt");
        string up = Path.Combine(DataFolder, "users.txt");
        string rp = Path.Combine(DataFolder, "rides.txt");
        string suffix = "." + Guid.NewGuid().ToString("N") + ".tmp";
        string ct = cp + suffix, ut = up + suffix, rt = rp + suffix;
        try
        {
            Directory.CreateDirectory(DataFolder);
            // Перевіряємо всі цільові шляхи до заміни будь-якого файлу.
            if (Directory.Exists(cp) || Directory.Exists(up) || Directory.Exists(rp))
                throw new IOException("Замість файлу даних існує папка.");
            using (StreamWriter writer = new StreamWriter(ct, false, Encoding.UTF8))
            {
                writer.WriteLine(nextCatId.ToString(FileCulture));
                for (int i = 0; i < catCount; i++)
                    writer.WriteLine($"{catIds[i]}\t{EncodeField(catNames[i])}\t{catActive[i]}");
            }
            using (StreamWriter writer = new StreamWriter(ut, false, Encoding.UTF8))
            {
                writer.WriteLine(nextUserId.ToString(FileCulture));
                for (int i = 0; i < userCount; i++)
                    writer.WriteLine($"{userIds[i]}\t{EncodeField(logins[i])}\t{hashes[i]}\t{EncodeField(fullNames[i])}\t{EncodeField(roles[i])}\t{userActive[i]}");
            }
            using (StreamWriter writer = new StreamWriter(rt, false, Encoding.UTF8))
            {
                writer.WriteLine(nextId.ToString(FileCulture));
                for (int i = 0; i < rideCount; i++)
                    writer.WriteLine($"{ids[i]}\t{EncodeField(drivers[i])}\t{dates[i].ToString(FileDateFormat, FileCulture)}\t{EncodeField(pickups[i])}\t{EncodeField(destinations[i])}\t{FileNumber(distances[i])}\t{FileNumber(rates[i])}\t{paymentIds[i]}");
            }
            File.Move(ct, cp, true);
            File.Move(ut, up, true);
            File.Move(rt, rp, true);
            dirty = false;
            Console.WriteLine($"Збережено: {rideCount} поїздок, {catCount} способів оплати, {userCount} користувачів.");
            return true;
        }
        catch (UnauthorizedAccessException ex) { Console.WriteLine("Немає доступу: " + ex.Message); }
        catch (IOException ex) { Console.WriteLine("Помилка запису: " + ex.Message); }
        finally
        {
            RemoveTempDataFile(ct);
            RemoveTempDataFile(ut);
            RemoveTempDataFile(rt);
        }
        return false;
    }

    // Очищення тимчасових файлів не повинне приховувати початкову помилку.
    static void RemoveTempDataFile(string path)
    {
        try { if (File.Exists(path)) File.Delete(path); }
        catch (UnauthorizedAccessException ex) { Console.WriteLine("Не вдалося прибрати тимчасовий файл: " + ex.Message); }
        catch (IOException ex) { Console.WriteLine("Не вдалося прибрати тимчасовий файл: " + ex.Message); }
    }

    // Не замінюємо пошкоджені байти символом заміни: файл має бути UTF-8.
    static StreamReader OpenDataReader(string path)
    {
        return new StreamReader(path, new UTF8Encoding(true, true), false);
    }

    static int ReadNextId(StreamReader reader)
    {
        if (!ParseFileInt(reader.ReadLine() ?? "", out int value) || value < 1)
            throw new InvalidDataException("Некоректний наступний номер у заголовку.");
        return value;
    }

    static void CheckFileRow(bool valid, string file, int line)
    {
        if (!valid) throw new InvalidDataException($"{file}, рядок {line}: некоректні дані або переповнення.");
    }

    // Спочатку читаємо довідник, потім користувачів і поїздки.
    // До успішної перевірки всіх файлів поточне сховище не змінюємо.
    static bool LoadData(int[] ids, string[] drivers, DateTime[] dates,
        string[] pickups, string[] destinations, double[] distances, double[] rates,
        int[] paymentIds, ref int rideCount, ref int nextId)
    {
        string cp = Path.Combine(DataFolder, "payments.txt");
        string up = Path.Combine(DataFolder, "users.txt");
        string rp = Path.Combine(DataFolder, "rides.txt");
        if (!File.Exists(cp) && !File.Exists(up) && !File.Exists(rp))
        {
            Console.WriteLine("Файлів даних ще немає.");
            return false;
        }
        try
        {
            int[] ci = new int[CatCapacity];
            string[] cn = new string[CatCapacity];
            bool[] ca = new bool[CatCapacity];
            int cc = 0, nc;
            using (StreamReader reader = OpenDataReader(cp))
            {
                nc = ReadNextId(reader);
                string? line;
                int number = 1;
                while ((line = reader.ReadLine()) != null)
                {
                    number++;
                    string[] p = line.Split('\t');
                    CheckFileRow(p.Length == 3 && cc < CatCapacity, cp, number);
                    int id = 0;
                    bool active = false;
                    string name = Normalize(DecodeField(p[1]));
                    CheckFileRow(ParseFileInt(p[0], out id) && id > 0 && id < nc &&
                        bool.TryParse(p[2], out active) && IsValidText(name, false) && name == Normalize(name), cp, number);
                    for (int j = 0; j < cc; j++)
                        CheckFileRow(ci[j] != id && !string.Equals(cn[j], name, StringComparison.OrdinalIgnoreCase), cp, number);
                    ci[cc] = id; cn[cc] = name; ca[cc] = active; cc++;
                }
            }
            int[] ui = new int[UserCapacity], uh = new int[UserCapacity];
            string[] ul = new string[UserCapacity], un = new string[UserCapacity], ur = new string[UserCapacity];
            bool[] ua = new bool[UserCapacity];
            int uc = 0, nu;
            bool hasAdmin = false;
            using (StreamReader reader = OpenDataReader(up))
            {
                nu = ReadNextId(reader);
                string? line;
                int number = 1;
                while ((line = reader.ReadLine()) != null)
                {
                    number++;
                    string[] p = line.Split('\t');
                    CheckFileRow(p.Length == 6 && uc < UserCapacity, up, number);
                    int id = 0, hash = 0;
                    bool active = false;
                    string login = DecodeField(p[1]), name = DecodeField(p[3]), role = DecodeField(p[4]);
                    CheckFileRow(ParseFileInt(p[0], out id) && id > 0 && id < nu && ValidLogin(login) &&
                        ParseFileInt(p[2], out hash) && IsValidText(name, true) &&
                        (role == AdminRole || role == UserRole) && bool.TryParse(p[5], out active), up, number);
                    for (int j = 0; j < uc; j++)
                        CheckFileRow(ui[j] != id && !SameLogin(ul[j], login), up, number);
                    ui[uc] = id; ul[uc] = login; uh[uc] = hash; un[uc] = name; ur[uc] = role; ua[uc] = active;
                    if (role == AdminRole && active) hasAdmin = true;
                    uc++;
                }
            }
            CheckFileRow(hasAdmin, up, 1);
            int[] ri = new int[ids.Length], rpays = new int[ids.Length];
            string[] rd = new string[ids.Length], rpick = new string[ids.Length], rdest = new string[ids.Length];
            DateTime[] rt = new DateTime[ids.Length];
            double[] rdist = new double[ids.Length], rrate = new double[ids.Length];
            int rc = 0, nr, excess = 0;
            using (StreamReader reader = OpenDataReader(rp))
            {
                nr = ReadNextId(reader);
                string? line;
                int number = 1;
                while ((line = reader.ReadLine()) != null)
                {
                    number++;
                    string[] p = line.Split('\t');
                    CheckFileRow(p.Length == 8, rp, number);
                    int id = 0, payment = 0;
                    DateTime date = default;
                    double distance = 0, rate = 0;
                    string driver = DecodeField(p[1]), pickup = DecodeField(p[3]), destination = DecodeField(p[4]);
                    CheckFileRow(ParseFileInt(p[0], out id) && id > 0 && id < nr &&
                        IsValidText(driver, true) && IsValidText(pickup, false) && IsValidText(destination, false) &&
                        DateTime.TryParseExact(p[2], FileDateFormat, FileCulture, DateTimeStyles.None, out date) && date <= DateTime.Now &&
                        ParseFileDouble(p[5], 0.1, 1000, out distance) && ParseFileDouble(p[6], 1, 1000, out rate) &&
                        ParseFileInt(p[7], out payment), rp, number);
                    bool paymentExists = false;
                    for (int j = 0; j < cc; j++) if (ci[j] == payment) paymentExists = true;
                    CheckFileRow(paymentExists, rp, number);
                    for (int j = 0; j < rc; j++) CheckFileRow(ri[j] != id, rp, number);
                    if (rc >= ids.Length) { excess++; continue; }
                    ri[rc] = id; rd[rc] = driver; rt[rc] = date; rpick[rc] = pickup; rdest[rc] = destination;
                    rdist[rc] = distance; rrate[rc] = rate; rpays[rc] = payment; rc++;
                }
            }
            for (int i = 0; i < CatCapacity; i++) { catIds[i] = ci[i]; catNames[i] = cn[i]; catActive[i] = ca[i]; }
            for (int i = 0; i < UserCapacity; i++) { userIds[i] = ui[i]; logins[i] = ul[i]; hashes[i] = uh[i]; fullNames[i] = un[i]; roles[i] = ur[i]; userActive[i] = ua[i]; }
            for (int i = 0; i < ids.Length; i++)
            {
                ids[i] = ri[i]; drivers[i] = rd[i]; dates[i] = rt[i]; pickups[i] = rpick[i]; destinations[i] = rdest[i];
                distances[i] = rdist[i]; rates[i] = rrate[i]; paymentIds[i] = rpays[i];
            }
            catCount = cc; nextCatId = nc; userCount = uc; nextUserId = nu; rideCount = rc; nextId = nr;
            dirty = false;
            Console.WriteLine($"Завантажено: {rideCount} поїздок, {catCount} способів оплати, {userCount} користувачів.");
            if (excess > 0) Console.WriteLine($"Не вмістилося записів: {excess}. Початковий файл не змінено.");
            return true;
        }
        catch (UnauthorizedAccessException ex) { Console.WriteLine("Немає доступу: " + ex.Message); }
        catch (FileNotFoundException ex) { Console.WriteLine("Відсутній файл даних: " + ex.Message); }
        catch (DirectoryNotFoundException ex) { Console.WriteLine("Відсутня папка даних: " + ex.Message); }
        catch (DecoderFallbackException ex) { Console.WriteLine("Пошкоджене кодування UTF-8: " + ex.Message); }
        catch (InvalidDataException ex) { Console.WriteLine("Помилка даних: " + ex.Message); }
        catch (IOException ex) { Console.WriteLine("Помилка читання: " + ex.Message); }
        catch (FormatException ex) { Console.WriteLine("Помилка формату: " + ex.Message); }
        Console.WriteLine("Поточні дані не змінено.");
        return false;
    }

    static bool ConfirmExit(int[] ids, string[] drivers, DateTime[] dates,
        string[] pickups, string[] destinations, double[] distances, double[] rates,
        int[] paymentIds, int rideCount, int nextId)
    {
        if (!dirty) return true;
        while (true)
        {
            Console.WriteLine("Є незбережені зміни: 1 — зберегти, 2 — вийти без збереження, 0 — скасувати вихід.");
            int action = ReadInt("Ваш вибір: ", 0, 2);
            if (action == 0) return false;
            if (action == 2) return true;
            if (SaveData(ids, drivers, dates, pickups, destinations, distances, rates, paymentIds, rideCount, nextId)) return true;
        }
    }

    // Лабораторна 16. CSV з роздільником «;» та форматом файлів UTF-8.
    const char CsvSeparator = ';';
    const string CsvHeader = "Номер;Водій;Дата й час;Адреса подачі;Адреса призначення;Відстань;Тариф;Код оплати";

    static string Escape(string value)
    {
        if (value.Contains(CsvSeparator) || value.Contains('"') ||
            value.Contains('\r') || value.Contains('\n'))
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        return value;
    }

    // Розбираємо один фізичний рядок, підтримуючи роздільники та подвоєні лапки.
    // Перенесення рядка в полі не допускаються перевіркою тексту поїздки.
    static bool TrySplitCsv(string line, out string[] fields)
    {
        fields = new string[8];
        int field = 0;
        int state = 0; // 0 — початок, 1 — звичайний текст, 2 — лапки, 3 — після лапок
        StringBuilder value = new StringBuilder();
        for (int i = 0; i < line.Length; i++)
        {
            char c = line[i];
            if (state == 2)
            {
                if (c == '"')
                {
                    if (i + 1 < line.Length && line[i + 1] == '"')
                    { value.Append('"'); i++; }
                    else state = 3;
                }
                else value.Append(c);
            }
            else if (c == CsvSeparator)
            {
                if (field >= fields.Length - 1) return false;
                fields[field++] = value.ToString();
                value.Clear();
                state = 0;
            }
            else if (state == 3) return false;
            else if (c == '"')
            {
                if (state != 0) return false;
                state = 2;
            }
            else { value.Append(c); state = 1; }
        }
        if (state == 2 || field != fields.Length - 1) return false;
        fields[field] = value.ToString();
        return true;
    }

    // Перевірка початкового тексту CSV до нормалізації: керівні та невидимі символи не маскуємо пробілами.
    static bool ValidCsvText(string value, bool driverName)
    {
        if (!IsWellFormedText(value)) return false;
        foreach (char c in value)
            if (char.IsControl(c) || char.GetUnicodeCategory(c) == UnicodeCategory.Format)
                return false;
        return IsValidText(Normalize(value), driverName);
    }

    static string CsvPath()
    {
        Console.Write("Шлях до CSV (Enter — data/rides.csv): ");
        string path = (Console.ReadLine() ?? "").Trim();
        return path.Length == 0 ? Path.Combine(DataFolder, "rides.csv") : path;
    }

    static bool FileIsBusy(IOException ex)
    {
        int code = ex.HResult & 0xFFFF;
        return code == 32 || code == 33 || code == 11 || code == 16;
    }

    static void ExportCsv(string path, int[] ids, string[] drivers, DateTime[] dates,
        string[] pickups, string[] destinations, double[] distances, double[] rates,
        int[] paymentIds, int rideCount)
    {
        try
        {
            if (path == Path.Combine(DataFolder, "rides.csv")) Directory.CreateDirectory(DataFolder);
            if (File.Exists(path) && !AskYes("CSV вже існує. Перезаписати?")) return;
            using (StreamWriter writer = new StreamWriter(path, false, new UTF8Encoding(true)))
            {
                writer.WriteLine(CsvHeader);
                for (int i = 0; i < rideCount; i++)
                    writer.WriteLine(string.Join(CsvSeparator.ToString(),
                        ids[i].ToString(FileCulture), Escape(drivers[i]),
                        dates[i].ToString(FileDateFormat, FileCulture), Escape(pickups[i]),
                        Escape(destinations[i]), FileNumber(distances[i]), FileNumber(rates[i]),
                        paymentIds[i].ToString(FileCulture)));
            }
            Console.WriteLine($"Експортовано записів: {rideCount}. Файл: {Path.GetFullPath(path)}");
        }
        catch (DirectoryNotFoundException) { Console.WriteLine("Папку не знайдено."); }
        catch (FileNotFoundException) { Console.WriteLine("Файл не знайдено."); }
        catch (UnauthorizedAccessException) { Console.WriteLine("Немає прав на запис у файл."); }
        catch (IOException ex) when (FileIsBusy(ex)) { Console.WriteLine("Файл зайнятий іншою програмою. Закрийте його."); }
        catch (IOException ex) { Console.WriteLine("Помилка запису CSV: " + ex.Message + ". Перевірте, чи файл не відкритий в Excel."); }
        catch (ArgumentException) { Console.WriteLine("Некоректний шлях до файлу."); }
        catch (NotSupportedException) { Console.WriteLine("Формат шляху не підтримується."); }
    }

    static void ImportCsv(string path, bool replace, int[] ids, string[] drivers, DateTime[] dates,
        string[] pickups, string[] destinations, double[] distances, double[] rates,
        int[] paymentIds, ref int rideCount, ref int nextId)
    {
        // Тимчасові паралельні масиви: помилка читання не руйнує наявні дані.
        int capacity = ids.Length;
        int[] ti = new int[capacity], tp = new int[capacity];
        string[] td = new string[capacity], ta = new string[capacity], tb = new string[capacity];
        DateTime[] tt = new DateTime[capacity];
        double[] tx = new double[capacity], tr = new double[capacity];
        int accepted = 0, rejected = 0, read = 0, overflow = 0, row = 0;
        int available = replace ? capacity : capacity - rideCount;
        try
        {
            using (StreamReader reader = new StreamReader(path, new UTF8Encoding(true, true), false))
            {
                string? line;
                while ((line = reader.ReadLine()) != null)
                {
                    row++;
                    if (row == 1)
                    {
                        if (!string.Equals(line, CsvHeader, StringComparison.Ordinal))
                        {
                            Console.WriteLine("Некоректний заголовок CSV. Дані не змінено.");
                            return;
                        }
                        continue;
                    }
                    read++;
                    string reason = "";
                    int sourceId = 0, payment = 0;
                    DateTime date = default;
                    double distance = 0, rate = 0;
                    string driver = "", pickup = "", destination = "";
                    if (!TrySplitCsv(line, out string[] f)) reason = "неправильна кількість полів або лапки";
                    else
                    {
                        driver = Normalize(f[1]); pickup = Normalize(f[3]); destination = Normalize(f[4]);
                        if (!ParseFileInt(f[0], out sourceId) || sourceId <= 0) reason = "некоректний номер";
                        else if (!ValidCsvText(f[1], true) || !ValidCsvText(f[3], false) || !ValidCsvText(f[4], false))
                            reason = "некоректне ім'я або адреса";
                        else if (!DateTime.TryParseExact(f[2], FileDateFormat, FileCulture, DateTimeStyles.None, out date) || date > DateTime.Now)
                            reason = "некоректна дата";
                        else if (!ParseFileDouble(f[5], 0.1, 1000, out distance) || !ParseFileDouble(f[6], 1, 1000, out rate))
                            reason = "некоректна відстань або тариф";
                        else if (!ParseFileInt(f[7], out payment) || CategoryIndex(payment) < 0)
                            reason = "невідомий спосіб оплати";
                        else if (accepted >= available) { reason = "сховище заповнене"; overflow++; }
                        else if (nextId >= int.MaxValue - accepted) reason = "вичерпано номери записів";
                    }
                    if (reason.Length != 0)
                    {
                        rejected++;
                        Console.WriteLine($"Рядок {row}: {reason}.");
                        continue;
                    }
                    // Нові номери призначає програма: уникнення конфліктів при імпорті.
                    ti[accepted] = nextId + accepted; td[accepted] = driver; tt[accepted] = date;
                    ta[accepted] = pickup; tb[accepted] = destination; tx[accepted] = distance;
                    tr[accepted] = rate; tp[accepted] = payment; accepted++;
                }
            }
        }
        catch (DirectoryNotFoundException) { Console.WriteLine("Папку не знайдено. Дані не змінено."); return; }
        catch (FileNotFoundException) { Console.WriteLine("CSV-файл не знайдено. Дані не змінено."); return; }
        catch (UnauthorizedAccessException) { Console.WriteLine("Немає прав на читання файлу."); return; }
        catch (IOException ex) when (FileIsBusy(ex)) { Console.WriteLine("Файл зайнятий іншою програмою."); return; }
        catch (IOException ex) { Console.WriteLine("Помилка читання CSV: " + ex.Message); return; }
        catch (DecoderFallbackException) { Console.WriteLine("Некоректне кодування UTF-8 у CSV. Дані не змінено."); return; }
        catch (ArgumentException) { Console.WriteLine("Некоректний шлях до файлу."); return; }
        catch (NotSupportedException) { Console.WriteLine("Формат шляху не підтримується."); return; }
        Console.WriteLine($"Прочитано: {read}; прийнято: {accepted}; відкинуто: {rejected}; не вмістилося: {overflow}.");
        if (accepted == 0)
        {
            if (replace && read == 0 && row == 1)
            {
                // CSV тільки із заголовком означає порожнє сховище.
                rideCount = 0; dirty = true;
                Console.WriteLine("Сховище замінено порожнім CSV.");
            }
            else Console.WriteLine("Немає прийнятих записів. Поточні дані збережено.");
            return;
        }
        if (replace) rideCount = 0;
        for (int i = 0; i < accepted; i++)
        {
            int k = rideCount++;
            ids[k] = ti[i]; drivers[k] = td[i]; dates[k] = tt[i]; pickups[k] = ta[i]; destinations[k] = tb[i];
            distances[k] = tx[i]; rates[k] = tr[i]; paymentIds[k] = tp[i];
        }
        nextId += accepted;
        dirty = true;
        Console.WriteLine($"У сховищі: {rideCount}. Для постійного збереження виберіть пункт 7.");
    }

    static void CsvMenu(int currentUser, int[] ids, string[] drivers, DateTime[] dates,
        string[] pickups, string[] destinations, double[] distances, double[] rates,
        int[] paymentIds, ref int rideCount, ref int nextId)
    {
        if (!RequireAdmin(currentUser)) return;
        Console.WriteLine("1 — Експорт CSV; 2 — Імпорт CSV; 0 — Назад");
        int action = ReadInt("Ваш вибір: ", 0, 2);
        if (action == 0) return;
        if (action == 1)
            ExportCsv(CsvPath(), ids, drivers, dates, pickups, destinations, distances, rates, paymentIds, rideCount);
        else
        {
            Console.WriteLine("1 — Додати до наявних; 2 — Замінити всі поїздки; 0 — Назад");
            int mode = ReadInt("Ваш вибір: ", 0, 2);
            if (mode == 0 || (mode == 2 && !AskYes("Замінити всі наявні поїздки?"))) return;
            ImportCsv(CsvPath(), mode == 2, ids, drivers, dates, pickups, destinations,
                distances, rates, paymentIds, ref rideCount, ref nextId);
        }
    }

    static void Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        if (args.Length == 1 && args[0] == "--self-test")
        {
            Environment.ExitCode = RunSelfTests();
            return;
        }
        bool running = true;

        const int Capacity = 100;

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
        if (!LoadData(ids, drivers, dates, pickupAddresses, destinationAddresses,
            distances, rates, paymentIds, ref rideCount, ref nextId))
        {
            InitializePayments();
            InitializeUsers();
            // Початкові демонстраційні дані не перезаписують файли автоматично.
            dirty = false;
        }
        int currentUser = -1;

        while (running)
        {
            if (currentUser < 0)
            {
                currentUser = AuthenticationMenu();
                if (currentUser < 0)
                {
                    if (ConfirmExit(ids, drivers, dates, pickupAddresses, destinationAddresses,
                        distances, rates, paymentIds, rideCount, nextId)) break;
                    continue;
                }
            }
            ShowMenu(currentUser);
            string choice = Console.ReadLine() ?? "";

            switch (choice)
            {
                case "1":
                    ShowRides(ids, drivers, dates, pickupAddresses,
                        destinationAddresses, distances, rates,
                        paymentIds, rideCount);
                    break;

                case "2":
                    AddRide(currentUser, ids, drivers, dates, pickupAddresses,
                        destinationAddresses, distances, rates,
                        paymentIds, ref rideCount, ref nextId);
                    break;

                case "3":
                    SearchRides(ids, drivers, dates, pickupAddresses,
                          destinationAddresses, distances, rates,
                          paymentIds, rideCount);
                    break;
                case "4":
                    EditRide(currentUser, ids, drivers, dates, pickupAddresses,
                        destinationAddresses, distances, rates,
                        paymentIds, rideCount);
                    break;

                case "5":
                    DeleteRide(currentUser, ids, drivers, dates, pickupAddresses,
                        destinationAddresses, distances, rates,
                        paymentIds, ref rideCount);
                    break;

                case "6":
                    ShowPaymentGrid(paymentIds, dates, distances, rideCount);
                    break;

                case "16":
                    PaymentMenu(currentUser);
                    break;

                case "7":
                    if (RequireAdmin(currentUser))
                        SaveData(ids, drivers, dates, pickupAddresses, destinationAddresses,
                            distances, rates, paymentIds, rideCount, nextId);
                    break;
                case "8":
                    if (RequireAdmin(currentUser) && (!dirty || AskYes("Відкинути незбережені зміни?")))
                    {
                        if (LoadData(ids, drivers, dates, pickupAddresses, destinationAddresses,
                            distances, rates, paymentIds, ref rideCount, ref nextId))
                        {
                            Console.WriteLine("Увійдіть повторно після завантаження користувачів.");
                            currentUser = -1;
                        }
                    }
                    break;
                case "9":
                    CsvMenu(currentUser, ids, drivers, dates, pickupAddresses,
                        destinationAddresses, distances, rates, paymentIds,
                        ref rideCount, ref nextId);
                    break;

                case "10":
                    FillTestRides(currentUser, ids, drivers, dates, pickupAddresses,
                        destinationAddresses, distances, rates,
                        paymentIds, ref rideCount, ref nextId);
                    break;

                case "11":
                    DateTime shiftStart = ReadDate(
                        "Початок зміни (дд.мм.рррр гг:хх): ");

                    DateTime shiftEnd = ReadDate(
                        "Кінець зміни (дд.мм.рррр гг:хх): ");

                    if (shiftEnd <= shiftStart)
                    {
                        Console.WriteLine("Некоректний період зміни.");
                        break;
                    }

                    ShowRevenue(drivers, dates, distances,
                        rates, rideCount, shiftStart, shiftEnd);
                    break;

                case "12": ShowAbout(); break;
                case "13": ShowFareTable(); break;
                case "14": ShowDriversTable(); break;
                case "15":
                    ShowRideSummary(ids, drivers, dates, distances, rates, rideCount);
                    break;

                case "17": ShowEncodingExperiment(); break;
                case "18": ChangePassword(currentUser); break;
                case "19": currentUser = -1; break;
                case "0":
                    if (ConfirmExit(ids, drivers, dates, pickupAddresses, destinationAddresses,
                        distances, rates, paymentIds, rideCount, nextId)) running = false;
                    break;

                default:
                    Console.WriteLine("Немає такого пункту.");
                    break;
            }

            if (running && currentUser >= 0)
                Pause();
        }
    }


    static void ShowMenu(int currentUser)
    {
        Console.WriteLine("=== Служба таксі ===");
        Console.WriteLine($"Користувач: {logins[currentUser]} ({roles[currentUser]})");
        bool admin = roles[currentUser] == AdminRole;
        Console.WriteLine("1 — Показати всі поїздки");
        if (admin) Console.WriteLine("2 — Додати поїздку");
        Console.WriteLine("3 — Знайти поїздку");
        if (admin) Console.WriteLine("4 — Змінити поїздку");
        if (admin) Console.WriteLine("5 — Видалити поїздку");
        Console.WriteLine("6 — Зведена таблиця");
        if (admin) Console.WriteLine("7 — Зберегти у файл");
        if (admin) Console.WriteLine("8 — Завантажити з файлу");
        if (admin) Console.WriteLine("9 — Експорт та імпорт CSV");
        if (admin) Console.WriteLine("10 — Додати тестові поїздки");
        Console.WriteLine("11 — Виторг водіїв за зміну");
        Console.WriteLine("12 — Про програму");
        Console.WriteLine("13 — Таблиця вартості");
        Console.WriteLine("14 — Завантаженість водіїв");
        Console.WriteLine("15 — Підсумки поїздок");
        if (admin) Console.WriteLine("16 — Довідник способів оплати");
        Console.WriteLine("17 — Дослід із Unicode та UTF-8");
        Console.WriteLine("18 — Змінити пароль");
        Console.WriteLine("19 — Вийти з облікового запису");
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
    static string ReadText(string prompt, bool driverName = false)
    {
        while (true)
        {
            Console.Write(prompt);
            string value = Normalize(Console.ReadLine() ?? "");

            if (IsValidText(value, driverName))
            {
                return value;
            }

            Console.WriteLine(driverName ? "Ім’я повинно містити щонайменше дві літери, без цифр." : "Введіть мінімум два допустимі символи.");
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
    static void AddRide(int currentUser, int[] ids, string[] drivers,
        DateTime[] dates, string[] pickupAddresses,
        string[] destinationAddresses, double[] distances,
        double[] rates, int[] paymentIds,
        ref int rideCount, ref int nextId)
    {
        if (!RequireAdmin(currentUser)) return;
        if (rideCount >= ids.Length)
        {
            Console.WriteLine("Сховище заповнене.");
            return;
        }

        if (nextId >= int.MaxValue)
        {
            Console.WriteLine("Вичерпано номери поїздок.");
            return;
        }

        if (!HasActivePayments())
        {
            Console.WriteLine("Немає активних способів оплати. Відкрийте довідник (пункт 16).");
            return;
        }

        string driver = ReadText("Водій: ", true);

        DateTime date = ReadDate("Дата й час (дд.мм.рррр гг:хх): ");

        string pickup = ReadText("Адреса подачі: ");
        string destination = ReadText("Адреса призначення: ");

        double distance = ReadDouble("Відстань, км: ", 0.1, 1000);
        double rate = ReadDouble("Тариф за км, грн: ", 1, 1000);

        int payment = ChoosePayment();
        if (payment == -1)
            return;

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

        dirty = true;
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
        PrintRideHeader();
        for (int i = 0; i < rideCount; i++)
        {
            PrintRideRow(ids[i], drivers[i], dates[i], pickupAddresses[i],
                destinationAddresses[i], distances[i], rates[i], paymentIds[i]);
        }

        Console.WriteLine($"\nУсього поїздок: {rideCount}");
    }
    // Заповнення сховища тестовими поїздками
    static void FillTestRides(int currentUser, int[] ids, string[] drivers,
        DateTime[] dates, string[] pickupAddresses,
        string[] destinationAddresses, double[] distances,
        double[] rates, int[] paymentIds,
        ref int rideCount, ref int nextId)
    {
        if (!RequireAdmin(currentUser)) return;
        if (ids.Length - rideCount < 6)
        {
            Console.WriteLine("Недостатньо вільного місця.");
            return;
        }

        if (nextId > int.MaxValue - 6)
        {
            Console.WriteLine("Вичерпано номери поїздок.");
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
        int[] activeIds = new int[CatCapacity];
        int activeCount = 0;
        for (int i = 0; i < catCount; i++)
            if (catActive[i])
                activeIds[activeCount++] = catIds[i];

        if (activeCount == 0)
        {
            Console.WriteLine("Немає активних способів оплати.");
            return;
        }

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
            paymentIds[rideCount] = activeIds[i % activeCount];

                       rideCount++;
            nextId++;
        }

        dirty = true;
        Console.WriteLine("Додано 6 тестових поїздок.");
    }

    // Підрахунок виторгу одного водія за зміну
    static double CalculateDriverRevenue(
        string[] drivers, DateTime[] dates,
        double[] distances, double[] rates,
        int rideCount, string driver,
        DateTime shiftStart, DateTime shiftEnd)
    {
        double total = 0;

        for (int i = 0; i < rideCount; i++)
        {
            if (SameDriver(drivers[i], driver)
                && dates[i] >= shiftStart
                && dates[i] < shiftEnd)
            {
                total += CalculateRideCost(distances[i], rates[i]);
            }
        }

        return total;
    }

    // Виведення виторгу всіх водіїв за зміну
    static void ShowRevenue(string[] drivers,
        DateTime[] dates, double[] distances,
        double[] rates, int rideCount,
        DateTime shiftStart, DateTime shiftEnd)
    {
        Console.WriteLine("\n=== Виторг водіїв за зміну ===");
        Console.WriteLine($"{"Водій",-25} {"Виторг, грн",15}");
        Console.WriteLine(new string('-', 41));

        double grandTotal = 0;
        int found = 0;

        for (int i = 0; i < rideCount; i++)
        {
            if (dates[i] < shiftStart || dates[i] >= shiftEnd)
                continue;

            bool alreadyShown = false;

            for (int j = 0; j < i; j++)
            {
                if (SameDriver(drivers[j], drivers[i])
                    && dates[j] >= shiftStart
                    && dates[j] < shiftEnd)
                {
                    alreadyShown = true;
                    break;
                }
            }

            if (!alreadyShown)
            {
                double revenue = CalculateDriverRevenue(
                    drivers, dates, distances, rates,
                    rideCount, drivers[i], shiftStart, shiftEnd);

                Console.WriteLine($"{Fit(drivers[i],25)} {revenue,15:F2}");

                grandTotal += revenue;
                found++;
            }
        }

        if (found == 0)
            Console.WriteLine("За цю зміну поїздок немає.");
        else
            Console.WriteLine($"{"Загальний виторг",-25} {grandTotal,15:F2}");
    }          

    // Довідник: код залишається незмінним, навіть якщо позицію вимкнено.
    static void InitializePayments()
    {
        if (catCount != 0) return;
        AddPaymentValue("Готівка");
        AddPaymentValue("Картка");
        AddPaymentValue("Онлайн");
    }

    static bool AddPaymentValue(string name)
    {
        return AddPaymentValue(name, out _);
    }

    static bool AddPaymentValue(string name, out string error)
    {
        name = Normalize(name);
        error = "";
        if (!IsValidText(name, false))
            error = "Некоректна назва способу оплати.";
        else if (catCount >= CatCapacity)
            error = "Довідник заповнений.";
        else if (nextCatId <= 0 || nextCatId == int.MaxValue)
            error = "Вичерпано коди способів оплати.";
        else
        {
            for (int i = 0; i < catCount; i++)
                if (string.Equals(catNames[i], name, StringComparison.OrdinalIgnoreCase))
                {
                    error = "Така назва вже існує.";
                    break;
                }
        }
        if (error.Length != 0) return false;
        catIds[catCount] = nextCatId++;
        catNames[catCount] = name;
        catActive[catCount] = true;
        catCount++;
        dirty = true;
        return true;
    }

    static int CategoryIndex(int id)
    {
        for (int i = 0; i < catCount; i++)
            if (catIds[i] == id) return i;
        return -1;
    }

    static string CategoryName(int id)
    {
        int index = CategoryIndex(id);
        return index < 0 ? "(невідома)" : catNames[index];
    }

    static bool HasActivePayments()
    {
        for (int i = 0; i < catCount; i++)
            if (catActive[i]) return true;
        return false;
    }

    static void ShowPayments(bool activeOnly)
    {
        Console.WriteLine("\n=== Способи оплати ===");
        Console.WriteLine($"{"Код",5} {"Назва",-25} Статус");
        int shown = 0;
        for (int i = 0; i < catCount; i++)
        {
            if (activeOnly && !catActive[i]) continue;
            Console.WriteLine($"{catIds[i],5} {Fit(catNames[i],25)} {(catActive[i] ? "Активний" : "Вимкнений")}");
            shown++;
        }
        if (shown == 0) Console.WriteLine("Немає доступних позицій.");
    }

    static void PaymentMenu(int currentUser)
    {
        if (!RequireAdmin(currentUser)) return;
        while (true)
        {
            Console.WriteLine("\n=== Довідник способів оплати ===");
            Console.WriteLine("1 — Переглянути всі позиції");
            Console.WriteLine("2 — Додати спосіб оплати");
            Console.WriteLine("3 — Вимкнути позицію");
            Console.WriteLine("4 — Увімкнути позицію");
            Console.WriteLine("0 — Назад");
            int choice = ReadInt("Ваш вибір: ", 0, 4);
            if (choice == 0) return;
            if (choice == 1) ShowPayments(false);
            else if (choice == 2)
            {
                if (catCount >= CatCapacity)
                    Console.WriteLine("Довідник заповнений.");
                else if (AddPaymentValue(ReadText("Назва способу оплати: "), out string error))
                    Console.WriteLine("Спосіб оплати додано.");
                else
                    Console.WriteLine(error);
            }
            else
            {
                ShowPayments(false);
                int index = CategoryIndex(ReadInt("Код позиції: ", 1, int.MaxValue));
                if (index < 0) Console.WriteLine("Позицію не знайдено.");
                else
                {
                    catActive[index] = choice == 4;
                    dirty = true;
                    Console.WriteLine(catActive[index] ? "Позицію увімкнено." : "Позицію вимкнено.");
                }
            }
        }
    }

    static int ChoosePayment()
    {
        if (!HasActivePayments())
        {
            Console.WriteLine("Немає активних способів оплати. Додайте або увімкніть позицію в довіднику.");
            return -1;
        }
        ShowPayments(true);
        while (true)
        {
            int id = ReadInt("Код способу оплати: ", 1, int.MaxValue);
            int index = CategoryIndex(id);
            if (index >= 0 && catActive[index]) return id;
            Console.WriteLine("Оберіть код активної позиції.");
        }
    }

    static int EditPayment(int current)
    {
        if (!HasActivePayments())
        {
            Console.WriteLine("Немає активних способів оплати. Стару оплату збережено.");
            return current;
        }
        ShowPayments(true);
        while (true)
        {
            Console.Write($"Спосіб оплати [{CategoryName(current)}]: ");
            string input = (Console.ReadLine() ?? "").Trim();
            if (input.Length == 0) return current;
            if (int.TryParse(input, out int id))
            {
                int index = CategoryIndex(id);
                if (index >= 0 && catActive[index]) return id;
            }
            Console.WriteLine("Введіть код активної позиції або натисніть Enter.");
        }
    }

    // Рядки — способи оплати, стовпці — місяці вибраного року.
    // Один метод будує обидва режими: кількість або суму відстаней.
    static double[,] BuildGrid(int[] paymentIds, DateTime[] dates,
        double[] distances, int rideCount, int year, bool sumMode)
    {
        double[,] grid = new double[catCount, 12];
        for (int i = 0; i < rideCount; i++)
        {
            if (dates[i].Year != year) continue;
            int row = CategoryIndex(paymentIds[i]);
            int col = dates[i].Month - 1;
            if (row >= 0 && col >= 0 && col < grid.GetLength(1))
                grid[row, col] += sumMode ? distances[i] : 1;
        }
        return grid;
    }

    static string GridNumber(double value, bool sumMode)
    {
        return value.ToString(sumMode ? "F2" : "F0");
    }

    static void PrintPaymentGrid(double[,] grid, bool sumMode)
    {
        int rows = grid.GetLength(0);
        int cols = grid.GetLength(1);
        double[] colTotals = new double[cols];
        double grandTotal = 0;
        Console.Write($"{"Спосіб оплати",-25}");
        for (int j = 0; j < cols; j++) Console.Write($"{j + 1,9}");
        Console.WriteLine($"{"Разом",12}");
        for (int i = 0; i < rows; i++)
        {
            double rowTotal = 0;
            Console.Write($"{Fit(catNames[i],25)}");
            for (int j = 0; j < cols; j++)
            {
                double value = grid[i, j];
                Console.Write($"{GridNumber(value, sumMode),9}");
                rowTotal += value;
                colTotals[j] += value;
            }
            Console.WriteLine($"{GridNumber(rowTotal, sumMode),12}");
            grandTotal += rowTotal;
        }
        double columnSum = 0;
        Console.Write($"{"Разом",-25}");
        for (int j = 0; j < cols; j++)
        {
            Console.Write($"{GridNumber(colTotals[j], sumMode),9}");
            columnSum += colTotals[j];
        }
        Console.WriteLine($"{GridNumber(grandTotal, sumMode),12}");
        bool equal = Math.Abs(grandTotal - columnSum) <= 1e-8 * Math.Max(1, Math.Abs(grandTotal));
        Console.WriteLine($"Сума рядків: {GridNumber(grandTotal, sumMode)}; сума стовпців: {GridNumber(columnSum, sumMode)}");
        Console.WriteLine(equal ? "Перевірка підсумків: збігаються." : "Помилка підсумків.");
    }

    // Незалежна звірка з початковими записами: пропущені коди не ховаються
    // за формально рівними підсумками рядків і стовпців.
    static bool VerifyPaymentGrid(double[,] grid, int[] paymentIds,
        DateTime[] dates, double[] distances, int rideCount, int year,
        bool sumMode, out double expected, out double actual, out int unknown)
    {
        expected = 0;
        actual = 0;
        unknown = 0;
        for (int i = 0; i < rideCount; i++)
        {
            if (dates[i].Year != year) continue;
            expected += sumMode ? distances[i] : 1;
            if (CategoryIndex(paymentIds[i]) < 0) unknown++;
        }
        for (int i = 0; i < grid.GetLength(0); i++)
            for (int j = 0; j < grid.GetLength(1); j++)
                actual += grid[i, j];
        return unknown == 0 && Math.Abs(expected - actual) <=
            1e-8 * Math.Max(1, Math.Abs(expected));
    }

    static void ShowPaymentGrid(int[] paymentIds, DateTime[] dates,
        double[] distances, int rideCount)
    {
        if (rideCount == 0)
        {
            Console.WriteLine("Поїздок поки немає.");
            return;
        }
        int year = ReadInt("Рік: ", 1, 9999);
        Console.WriteLine("1 — Кількість поїздок");
        Console.WriteLine("2 — Сумарна відстань, км");
        bool sumMode = ReadInt("Режим: ", 1, 2) == 2;
        Console.WriteLine($"\n=== Зведена таблиця за {year} рік: {(sumMode ? "відстань, км" : "кількість поїздок")} ===");
        double[,] grid = BuildGrid(paymentIds, dates, distances, rideCount, year, sumMode);
        PrintPaymentGrid(grid, sumMode);
        bool verified = VerifyPaymentGrid(grid, paymentIds, dates, distances,
            rideCount, year, sumMode, out double expected, out double actual, out int unknown);
        Console.WriteLine($"За початковими записами: {GridNumber(expected, sumMode)}; у таблиці: {GridNumber(actual, sumMode)}");
        if (unknown > 0)
            Console.WriteLine($"Записів з невідомим кодом оплати: {unknown}.");
        Console.WriteLine(verified ? "Звірка з записами: успішна." : "Увага: таблиця не охоплює всі записи або підсумки не збігаються.");
    }

    // Лабораторна 17: самоперевірка у тимчасовій папці.
    static void CheckTest(string name, bool condition, ref int passed, ref int total)
    {
        total++;
        if (condition) passed++;
        Console.WriteLine($"[{(condition ? "OK" : "FAIL")}] {name}");
    }

    static int RunSelfTests()
    {
        string original = Directory.GetCurrentDirectory();
        string temporary = Path.Combine(Path.GetTempPath(), "TaxiTests-" + Guid.NewGuid().ToString("N"));
        TextReader oldInput = Console.In;
        int passed = 0, total = 0;
        Directory.CreateDirectory(temporary);
        try
        {
            Directory.SetCurrentDirectory(temporary);
            InitializePayments();
            InitializeUsers();
            int admin = FindUser("admin");
            AddUser("student", "Тестовий Користувач", "test123", UserRole);
            CheckTest("Ролі користувачів", RequireAdmin(admin) && !RequireAdmin(FindUser("student")), ref passed, ref total);
            CheckTest("Відбиток пароля", PasswordHash("test123") == hashes[FindUser("student")] && PasswordHash("wrong") != hashes[FindUser("student")], ref passed, ref total);
            CheckTest("Межі довжини логіна", ValidLogin("abc") && ValidLogin(new string('a', 20)) && !ValidLogin("ab") && !ValidLogin(new string('a', 21)), ref passed, ref total);
            CheckTest("Логін без невидимих символів", !ValidLogin("ab\u200Bcd") && !ValidLogin("ab cd") && !ValidLogin("ab\uD800cd") && ValidLogin("студент_1"), ref passed, ref total);
            CheckTest("Еквівалентність логінів Unicode", SameLogin("Їжак", "І\u0308ЖАК") && FindUser("STUDENT") == FindUser("student") && !SameLogin("admin", "student"), ref passed, ref total);
            CheckTest("Межі довжини пароля", ValidNewPassword("abcd") && ValidNewPassword(new string('a', 128)) && !ValidNewPassword("abc") && !ValidNewPassword(new string('a', 129)), ref passed, ref total);
            CheckTest("Некоректні символи пароля", !ValidNewPassword("    ") && !ValidNewPassword("abc\u0000") && !ValidNewPassword("abc\uD800") && ValidNewPassword("тест 123"), ref passed, ref total);
            CheckTest("Підтвердження пароля", ConfirmNewPassword("test123", "test123") && !ConfirmNewPassword("test123", "TEST123") && !ConfirmNewPassword("abc", "abc"), ref passed, ref total);
            CheckTest("Нормалізація", Normalize("  Коваль   Іван  ") == "Коваль Іван", ref passed, ref total);
            CheckTest("Unicode NFC", Normalize("  І\u0308жак\tІван  ") == "Їжак Іван", ref passed, ref total);
            CheckTest("Ім’я з комбінованою літерою", IsValidText("І\u0308жак Іван", true), ref passed, ref total);
            CheckTest("Некоректний UTF-16", !IsValidText("А\uD800Б", true) && !IsValidText("А\uDC00Б", false), ref passed, ref total);
            CheckTest("Перевірка імені", IsValidText("Коваль Іван", true) && !IsValidText("123", true) && !IsValidText("А", true), ref passed, ref total);
            CheckTest("Пошук без регістру", TextMatches("Коваль Іван", "кОвАлЬ", false) && TextMatches("Коваль Іван", "ков", true) && !TextMatches("Коваль Іван", "іван", true), ref passed, ref total);
            CheckTest("Пошук різних апострофів", TextMatches("Лук’яненко Іван", "лук'ян", true) && TextMatches("вул. Лукʼянівська", "лук‘ян", false), ref passed, ref total);
            CheckTest("Пошук порожнього рядка", !TextMatches("Коваль", "   ", false) && !TextMatches("Коваль", "", true), ref passed, ref total);
            CheckTest("Групування імен з апострофом", SameDriver("Лук’яненко Іван", "  лук'яненко  іван ") && !SameDriver("Лук’яненко Іван", "Лук’яненко Петро"), ref passed, ref total);
            CheckTest("Ширина таблиці", Fit("123456789", 6) == "123..." && Fit("А", 3).Length == 3, ref passed, ref total);
            CheckTest("Дубль у довіднику", !AddPaymentValue("  готівка  "), ref passed, ref total);
            int savedCatId = nextCatId, savedCatCount = catCount;
            nextCatId = int.MaxValue;
            bool rejected = !AddPaymentValue("Переказ", out string catError);
            CheckTest("Вичерпання кодів довідника", rejected && catError == "Вичерпано коди способів оплати." && catCount == savedCatCount && nextCatId == int.MaxValue, ref passed, ref total);
            nextCatId = savedCatId;
            CheckTest("Порожня назва довідника", !AddPaymentValue("   ", out string nameError) && nameError == "Некоректна назва способу оплати." && catCount == savedCatCount && nextCatId == savedCatId, ref passed, ref total);
            CheckTest("Межі відстані", ParseFileDouble("0.1", 0.1, 1000, out _) && ParseFileDouble("1000", 0.1, 1000, out _) && !ParseFileDouble("-0.9", 0.1, 1000, out _) && !ParseFileDouble("1001", 0.1, 1000, out _), ref passed, ref total);
            CheckTest("Некоректне число", !ParseFileDouble("NaN", 0.1, 1000, out _) && !ParseFileDouble("abc", 0.1, 1000, out _), ref passed, ref total);
            int[] ids = new int[6], payments = new int[6];
            string[] drivers = new string[6], pickups = new string[6], destinations = new string[6];
            DateTime[] dates = new DateTime[6];
            double[] distances = new double[6], rates = new double[6];
            int count = 0, next = 1;
            DateTime start = DateTime.Today.AddDays(-1), end = DateTime.Today;
            CalculateRideSummary(ids, drivers, dates, distances, rates, count, start, end,
                out int n, out double revenue, out double min, out int minId, out double max, out int maxId,
                out double avg, out _, out _, out _, out _);
            CheckTest("Порожнє сховище", n == 0 && avg == 0 && minId == -1 && maxId == -1, ref passed, ref total);
            FillTestRides(admin, ids, drivers, dates, pickups, destinations, distances, rates, payments, ref count, ref next);
            CheckTest("Шість записів", count == 6 && next == 7 && ids[5] == 6, ref passed, ref total);
            AddRide(admin, ids, drivers, dates, pickups, destinations, distances, rates, payments, ref count, ref next);
            CheckTest("Повне сховище", count == 6 && next == 7, ref passed, ref total);
            CalculateRideSummary(ids, drivers, dates, distances, rates, count, start, end,
                out n, out revenue, out min, out minId, out max, out maxId,
                out avg, out _, out _, out int groups, out double shift);
            CheckTest("Підсумки", n == 6 && revenue == 796 && min == 3 && minId == 3 && max == 12 && maxId == 4 && Math.Abs(avg - 44.0 / 6) < 1e-9 && groups == 3 && shift == 796, ref passed, ref total);
            CheckTest("Неіснуючий номер", FindRideIndex(ids, count, 999) == -1, ref passed, ref total);
            double[,] grid = BuildGrid(payments, dates, distances, count, start.Year, true);
            double sum = 0;
            for (int i = 0; i < grid.GetLength(0); i++)
                for (int j = 0; j < grid.GetLength(1); j++) sum += grid[i, j];
            CheckTest("Зведена таблиця", sum == 44, ref passed, ref total);
            CheckTest("Звірка сумарної відстані", VerifyPaymentGrid(grid, payments, dates, distances, count, start.Year, true, out double expectedKm, out double actualKm, out int unknownKm) && expectedKm == 44 && actualKm == 44 && unknownKm == 0, ref passed, ref total);
            int[] gridIds = {catIds[0], catIds[0], int.MaxValue, catIds[1]};
            DateTime[] gridDates = {new DateTime(2026, 1, 1), new DateTime(2026, 12, 31), new DateTime(2026, 1, 2), new DateTime(2025, 12, 31)};
            double[] gridDistances = {2, 3, 4, 5};
            double[,] checkGrid = BuildGrid(gridIds, gridDates, gridDistances, 4, 2026, false);
            CheckTest("Звірка виявляє невідомий код", !VerifyPaymentGrid(checkGrid, gridIds, gridDates, gridDistances, 4, 2026, false, out double expectedCount, out double actualCount, out int missingCodes) && expectedCount == 3 && actualCount == 2 && missingCodes == 1, ref passed, ref total);
            bool wasActive = catActive[0];
            catActive[0] = false;
            gridIds[2] = catIds[1];
            checkGrid = BuildGrid(gridIds, gridDates, gridDistances, 4, 2026, false);
            CheckTest("Вимкнена оплата та межі року у таблиці", VerifyPaymentGrid(checkGrid, gridIds, gridDates, gridDistances, 4, 2026, false, out _, out double checkedCount, out _) && checkedCount == 3 && checkGrid[0, 0] == 1 && checkGrid[0, 11] == 1 && checkGrid[1, 0] == 1, ref passed, ref total);
            catActive[0] = wasActive;
            Console.SetIn(new StringReader("\n"));
            CheckTest("Enter залишає старе поле", EditText("Тест", "Стара адреса") == "Стара адреса", ref passed, ref total);
            Console.SetIn(new StringReader("1\nтак\n"));
            DeleteRide(admin, ids, drivers, dates, pickups, destinations, distances, rates, payments, ref count);
            CheckTest("Видалення першого", count == 5 && ids[0] == 2 && drivers[0] == "Петренко Олег" && distances[0] == 8 && rates[0] == 20 && payments[0] == 2 && dates[0] == start.AddHours(9) && pickups[0] == "вул. Собранецька, 15" && destinations[0] == "Залізничний вокзал", ref passed, ref total);
            Console.SetIn(new StringReader("6\nтак\n"));
            DeleteRide(admin, ids, drivers, dates, pickups, destinations, distances, rates, payments, ref count);
            CheckTest("Видалення останнього", count == 4 && ids[3] == 5 && ids[4] == 0, ref passed, ref total);
            CheckTest("CSV: лапки та роздільник", TrySplitCsv("1;Коваль;дата;" + Escape("вул.; \"А\"") + ";адреса;1;2;3", out string[] fields) && fields[3] == "вул.; \"А\"" && !TrySplitCsv("1;2", out _), ref passed, ref total);
            string path = "test.csv";
            ExportCsv(path, ids, drivers, dates, pickups, destinations, distances, rates, payments, count);
            CheckTest("Експорт", File.Exists(path) && File.ReadAllLines(path).Length == 5, ref passed, ref total);
            File.AppendAllText(path, "битий рядок\n");
            ImportCsv(path, false, ids, drivers, dates, pickups, destinations, distances, rates, payments, ref count, ref next);
            CheckTest("Імпорт і переповнення", count == 6 && next == 9 && ids[4] == 7 && ids[5] == 8, ref passed, ref total);
            CheckTest("Збереження", SaveData(ids, drivers, dates, pickups, destinations, distances, rates, payments, count, next), ref passed, ref total);
            int[] smallIds = new int[3], smallPayments = new int[3];
            string[] smallDrivers = new string[3], smallPickups = new string[3], smallDestinations = new string[3];
            DateTime[] smallDates = new DateTime[3];
            double[] smallDistances = new double[3], smallRates = new double[3];
            int smallCount = 0, smallNext = 1;
            bool loaded = LoadData(smallIds, smallDrivers, smallDates, smallPickups, smallDestinations,
                smallDistances, smallRates, smallPayments, ref smallCount, ref smallNext);
            CheckTest("Завантаження 6 записів у масив на 3", loaded && smallCount == 3 && smallNext == next && smallIds[0] == 2, ref passed, ref total);
            // Пошкоджений комплект файлів не повинен замінювати дані в пам'яті.
            string ridesPath = Path.Combine(DataFolder, "rides.txt");
            string usersPath = Path.Combine(DataFolder, "users.txt");
            byte[] savedRides = File.ReadAllBytes(ridesPath);
            int oldSmallCount = smallCount, oldSmallNext = smallNext, oldFirst = smallIds[0];
            using (FileStream stream = new FileStream(ridesPath, FileMode.Append))
                stream.WriteByte(0xFF);
            CheckTest("Пошкоджений UTF-8 не змінює сховище",
                !LoadData(smallIds, smallDrivers, smallDates, smallPickups, smallDestinations,
                    smallDistances, smallRates, smallPayments, ref smallCount, ref smallNext) &&
                smallCount == oldSmallCount && smallNext == oldSmallNext && smallIds[0] == oldFirst, ref passed, ref total);
            File.WriteAllBytes(ridesPath, savedRides);
            File.Move(usersPath, usersPath + ".bak");
            CheckTest("Відсутній файл користувачів не змінює сховище",
                !LoadData(smallIds, smallDrivers, smallDates, smallPickups, smallDestinations,
                    smallDistances, smallRates, smallPayments, ref smallCount, ref smallNext) &&
                smallCount == oldSmallCount && smallNext == oldSmallNext && smallIds[0] == oldFirst, ref passed, ref total);
            File.Move(usersPath + ".bak", usersPath);
            File.WriteAllText(ridesPath, "0\n", Encoding.UTF8);
            CheckTest("Некоректний заголовок не змінює сховище",
                !LoadData(smallIds, smallDrivers, smallDates, smallPickups, smallDestinations,
                    smallDistances, smallRates, smallPayments, ref smallCount, ref smallNext) &&
                smallCount == oldSmallCount && smallNext == oldSmallNext && smallIds[0] == oldFirst, ref passed, ref total);
            File.WriteAllBytes(ridesPath, savedRides);
            CheckTest("Після збереження немає тимчасових файлів",
                Directory.GetFiles(DataFolder, "*.tmp").Length == 0, ref passed, ref total);
            string paymentsPath = Path.Combine(DataFolder, "payments.txt");
            string oldPaymentsText = File.ReadAllText(paymentsPath);
            File.Move(ridesPath, ridesPath + ".bak");
            Directory.CreateDirectory(ridesPath);
            dirty = true;
            CheckTest("Конфлікт шляху не перезаписує довідник і не скидає dirty",
                !SaveData(ids, drivers, dates, pickups, destinations, distances, rates, payments, count, next) &&
                dirty && File.ReadAllText(paymentsPath) == oldPaymentsText &&
                Directory.GetFiles(DataFolder, "*.tmp").Length == 0, ref passed, ref total);
            Directory.Delete(ridesPath);
            File.Move(ridesPath + ".bak", ridesPath);
            string temporaryFile = Path.Combine(DataFolder, "cleanup-test.tmp");
            File.WriteAllText(temporaryFile, "test");
            RemoveTempDataFile(temporaryFile);
            RemoveTempDataFile(temporaryFile);
            CheckTest("Очищення тимчасового файлу повторно без помилки",
                !File.Exists(temporaryFile), ref passed, ref total);
            File.WriteAllText("empty.csv", CsvHeader + "\n");
            ImportCsv("empty.csv", true, ids, drivers, dates, pickups, destinations, distances, rates, payments, ref count, ref next);
            CheckTest("Заміна порожнім CSV", count == 0 && next == 9, ref passed, ref total);
            int exhausted = int.MaxValue;
            AddRide(admin, ids, drivers, dates, pickups, destinations, distances, rates, payments, ref count, ref exhausted);
            FillTestRides(admin, ids, drivers, dates, pickups, destinations, distances, rates, payments, ref count, ref exhausted);
            CheckTest("Вичерпання номерів", count == 0 && exhausted == int.MaxValue, ref passed, ref total);
            ImportCsv("missing.csv", false, ids, drivers, dates, pickups, destinations, distances, rates, payments, ref count, ref next);
            CheckTest("Відсутній CSV не змінює дані", count == 0 && next == 9, ref passed, ref total);
            // Некоректний заголовок або кодування не повинні змінити навіть заповнене сховище.
            string validCsvRow = "1;Коваль Іван;" + start.ToString(FileDateFormat, FileCulture) + ";Подача;Призначення;5;15;1";
            int beforeCsvCount = smallCount, beforeCsvNext = smallNext, beforeCsvId = smallIds[0];
            File.WriteAllText("wrong-header.csv", "Невідомий заголовок\n" + validCsvRow + "\n");
            ImportCsv("wrong-header.csv", true, smallIds, smallDrivers, smallDates, smallPickups,
                smallDestinations, smallDistances, smallRates, smallPayments, ref smallCount, ref smallNext);
            CheckTest("CSV: некоректний заголовок не змінює дані", smallCount == beforeCsvCount && smallNext == beforeCsvNext && smallIds[0] == beforeCsvId, ref passed, ref total);
            File.WriteAllText("no-header.csv", validCsvRow + "\n");
            ImportCsv("no-header.csv", true, smallIds, smallDrivers, smallDates, smallPickups,
                smallDestinations, smallDistances, smallRates, smallPayments, ref smallCount, ref smallNext);
            CheckTest("CSV: відсутній заголовок не змінює дані", smallCount == beforeCsvCount && smallNext == beforeCsvNext && smallIds[0] == beforeCsvId, ref passed, ref total);
            File.WriteAllText("bad-encoding.csv", CsvHeader + "\n" + validCsvRow + "\n");
            using (FileStream stream = new FileStream("bad-encoding.csv", FileMode.Append)) stream.WriteByte(0xFF);
            ImportCsv("bad-encoding.csv", true, smallIds, smallDrivers, smallDates, smallPickups,
                smallDestinations, smallDistances, smallRates, smallPayments, ref smallCount, ref smallNext);
            CheckTest("CSV: пошкоджений UTF-8 не змінює дані", smallCount == beforeCsvCount && smallNext == beforeCsvNext && smallIds[0] == beforeCsvId, ref passed, ref total);
            CheckTest("CSV: керівні та невидимі символи відхиляються",
                !ValidCsvText("Коваль\tІван", true) && !ValidCsvText("вул.\u200BМиру", false) &&
                !ValidCsvText("вул.\u0000Миру", false) && ValidCsvText("  вул.  Миру  ", false), ref passed, ref total);
            string csvQuotedAddress = "вул. Миру; буд. \"А\"";
            string csvDate = start.ToString(FileDateFormat, FileCulture);
            string csvGood = "1;Коваль Іван;" + csvDate + ";" + Escape(csvQuotedAddress) + ";Вокзал;5;15;1";
            string csvBadText = "2;Коваль Іван;" + csvDate + ";вул.\u200BМиру;Вокзал;5;15;1";
            string csvBadPayment = "3;Коваль Іван;" + csvDate + ";Подача;Вокзал;5;15;999999";
            string csvBadNumber = "4;Коваль Іван;" + csvDate + ";Подача;Вокзал;NaN;15;1";
            File.WriteAllText("mixed.csv", CsvHeader + "\n" + csvBadText + "\n" + csvGood + "\n" + csvBadPayment + "\n" + csvBadNumber + "\n");
            ImportCsv("mixed.csv", true, smallIds, smallDrivers, smallDates, smallPickups,
                smallDestinations, smallDistances, smallRates, smallPayments, ref smallCount, ref smallNext);
            CheckTest("CSV: імпорт пропускає пошкоджені поля", smallCount == 1 && smallNext == beforeCsvNext + 1 && smallIds[0] == beforeCsvNext, ref passed, ref total);
            CheckTest("CSV: адреса з лапками та роздільником збережена", smallPickups[0] == csvQuotedAddress && smallDistances[0] == 5 && smallRates[0] == 15 && smallPayments[0] == 1, ref passed, ref total);
            // Додаткові граничні тести: у small-масивах залишився один запис.
            int onlyId = smallIds[0];
            dirty = false;
            Console.SetIn(new StringReader(onlyId.ToString(FileCulture) + "\nні\n"));
            DeleteRide(admin, smallIds, smallDrivers, smallDates, smallPickups, smallDestinations,
                smallDistances, smallRates, smallPayments, ref smallCount);
            CheckTest("Скасування видалення не змінює запис", smallCount == 1 && smallIds[0] == onlyId && !dirty, ref passed, ref total);
            Console.SetIn(new StringReader(""));
            DeleteRide(FindUser("student"), smallIds, smallDrivers, smallDates, smallPickups, smallDestinations,
                smallDistances, smallRates, smallPayments, ref smallCount);
            CheckTest("Користувач без прав не може видалити запис", smallCount == 1 && smallIds[0] == onlyId && !dirty, ref passed, ref total);
            Console.SetIn(new StringReader(onlyId.ToString(FileCulture) + "\nтак\n"));
            DeleteRide(admin, smallIds, smallDrivers, smallDates, smallPickups, smallDestinations,
                smallDistances, smallRates, smallPayments, ref smallCount);
            CheckTest("Видалення єдиного запису очищає всі поля", smallCount == 0 && smallIds[0] == 0 &&
                smallDrivers[0] == "" && smallDates[0] == default && smallPickups[0] == "" &&
                smallDestinations[0] == "" && smallDistances[0] == 0 && smallRates[0] == 0 &&
                smallPayments[0] == 0 && dirty, ref passed, ref total);
            CheckTest("Обрізання не розриває сурогатну пару", Fit("AB😀CDEF", 6) == "AB ..." && IsWellFormedText(Fit("AB😀CDEF", 6)), ref passed, ref total);
            CheckTest("Повний символ зберігається на межі стовпця", Fit("A😀BCDEF", 6) == "A😀..." && Fit("A😀BCDEF", 6).Length == 6, ref passed, ref total);
            CheckTest("Ручне введення відхиляє невидимі символи", !IsValidText("вул.\u200BМиру", false) &&
                !IsValidText("вул.\U000E0001Миру", false) && IsValidText("вул. Миру", false), ref passed, ref total);
            Console.WriteLine($"\nУспішно: {passed}/{total}");
            return passed == total ? 0 : 1;
        }
        finally
        {
            Console.SetIn(oldInput);
            Directory.SetCurrentDirectory(original);
            Directory.Delete(temporary, true);
        }
    }
}
