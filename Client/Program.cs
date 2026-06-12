// Client/Program.cs
// ============================================================================
// ТОЧКА ВХОДА для клиентского приложения
// Клиент подключается к серверу, отправляет команды (Create, Read, Update, Delete)
// и получает ответы с сервера (успех или ошибка с пояснением)
// ============================================================================

using System.Text.Json;   // Пространство имен для работы с JSON (сериализация/десериализация)
using Core;               // Наши общие классы: Book, RequestDto, ResponseDto, перечисления
using Client;             // Наш класс TcpClient (работа с сокетом)

namespace Client;         // Пространство имен Client (должно совпадать с TcpClient.cs)

/// <summary>
/// Главный класс программы клиента
/// Содержит точку входа (Main) и все методы обработки команд
/// </summary>
class Program
{
    /// <summary>
    /// ТОЧКА ВХОДА в приложение
    /// static - метод принадлежит самому классу, не нужно создавать объект Program
    /// async - метод может выполнять асинхронные операции (await)
    /// Task - возвращаемый тип для асинхронного метода (вместо void)
    /// string[] args - аргументы командной строки (не используются, но должны быть)
    /// </summary>
    static async Task Main(string[] args)
    {
        // Выводим приветствие и информацию о программе
        Console.WriteLine("=== TCP КЛИЕНТ ===");
        Console.WriteLine("Программа для работы с библиотекой книг");
        Console.WriteLine();

        // ========================================================================
        // ОСНОВНОЙ ЦИКЛ ПРОГРАММЫ
        // while (true) - бесконечный цикл, выходим только при выборе пункта 5
        // ========================================================================
        while (true)
        {
            // ---------- ПОКАЗ МЕНЮ ----------
            Console.WriteLine("\n========== МЕНЮ ==========");
            Console.WriteLine("1 - Добавить новую книгу");      // CREATE
            Console.WriteLine("2 - Показать все книги");       // READ
            Console.WriteLine("3 - Обновить книгу");           // UPDATE
            Console.WriteLine("4 - Удалить книгу");            // DELETE
            Console.WriteLine("5 - Выход");                    // EXIT
            Console.WriteLine("===========================");
            Console.Write("Выберите действие (1-5): ");

            // Читаем строку, которую ввел пользователь
            // string? означает, что переменная может быть null (если пользователь нажал Ctrl+Z)
            string? input = Console.ReadLine();

            // ---------- ПРОВЕРКА НА ВЫХОД ----------
            // Если пользователь ввел "5" - выходим из программы
            if (input == "5")
            {
                Console.WriteLine("До свидания!");
                break;  // break прерывает цикл while, программа завершается
            }

            // ---------- ПРОВЕРКА ВВОДА ----------
            // int.TryParse() пытается преобразовать строку в число
            // Если преобразование успешно - возвращает true и записывает число в переменную command
            // Если нет - возвращает false
            if (!int.TryParse(input, out int command))
            {
                Console.WriteLine("Ошибка: введите число от 1 до 5");
                continue;  // continue - переходим к следующей итерации цикла (показываем меню заново)
            }

            // ========================================================================
            // СОЗДАНИЕ КЛИЕНТА И ПОДКЛЮЧЕНИЕ К СЕРВЕРУ
            // using - гарантирует, что после выхода из блока будет вызван Dispose() (закрытие сокета)
            // TcpClient - наш класс из файла TcpClient.cs
            // "127.0.0.1" - localhost (тот же компьютер)
            // 8888 - порт, на котором слушает сервер
            // ========================================================================
            using var client = new TcpClient("127.0.0.1", 8888);

            try
            {
                // Пытаемся подключиться к серверу
                // OpenConnectionAsync() - асинхронный метод, не блокирует поток
                await client.OpenConnectionAsync();

                // ---------- ОБРАБОТКА КОМАНД (switch) ----------
                // switch - конструкция выбора, как множество if-else, но удобнее
                switch (command)
                {
                    case 1:  // Если пользователь ввел 1
                        await HandleCreateAsync(client);
                        break;  // break выходит из switch

                    case 2:  // Если пользователь ввел 2
                        await HandleReadAsync(client);
                        break;

                    case 3:  // Если пользователь ввел 3
                        await HandleUpdateAsync(client);
                        break;

                    case 4:  // Если пользователь ввел 4
                        await HandleDeleteAsync(client);
                        break;

                    default:  // Если пользователь ввел что-то другое (не 1-4)
                        Console.WriteLine("Неизвестная команда. Выберите 1-5");
                        break;
                }
            }
            catch (Exception ex)  // Ловим любые ошибки (сервер не запущен, нет сети и т.д.)
            {
                Console.WriteLine($"Ошибка при подключении к серверу: {ex.Message}");
                Console.WriteLine("Убедитесь, что сервер запущен (порт 8888)");
            }

            // ---------- ПАУЗА ПЕРЕД ВОЗВРАТОМ В МЕНЮ ----------
            // Чтобы пользователь успел прочитать результат операции
            Console.WriteLine("\nНажмите любую клавишу для продолжения...");
            Console.ReadKey();  // Ждет нажатия любой клавиши
        }
    }

    // ============================================================================
    // ВСПОМОГАТЕЛЬНЫЕ МЕТОДЫ (обработчики команд)
    // ============================================================================

    /// <summary>
    /// Обработка команды CREATE (добавление новой книги)
    /// </summary>
    /// <param name="client">Подключенный TCP клиент</param>
    static async Task HandleCreateAsync(TcpClient client)
    {
        Console.WriteLine("\n--- ДОБАВЛЕНИЕ НОВОЙ КНИГИ ---");

        // ---------- ВВОД ДАННЫХ ОТ ПОЛЬЗОВАТЕЛЯ ----------
        Console.Write("Введите название книги: ");
        string? name = Console.ReadLine();      // ? - может быть null

        Console.Write("Введите автора: ");
        string? author = Console.ReadLine();

        Console.Write("Введите описание: ");
        string? description = Console.ReadLine();

        // ---------- ВАЛИДАЦИЯ НА СТОРОНЕ КЛИЕНТА ----------
        // Проверяем, что обязательные поля не пустые (сервер тоже проверит, но лучше проверить сразу)
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(author))
        {
            Console.WriteLine("Ошибка: Название и автор не могут быть пустыми!");
            return;  // Выходим из метода, ничего не отправляем
        }

        // ---------- СОЗДАНИЕ ОБЪЕКТА BOOK ----------
        // Id = 0 - сервер сам назначит ID (потому что Id генерируется на сервере)
        // ?? - оператор "null-объединение": если description == null, то используем string.Empty
        var book = new Book
        {
            Id = 0,                                            // 0 означает "сгенерируй новый ID"
            Name = name,                                       // Название из ввода пользователя
            Author = author,                                   // Автор из ввода пользователя
            Description = description ?? string.Empty          // Если null - пустая строка
        };

        // ---------- СЕРИАЛИЗАЦИЯ (превращение объекта в JSON) ----------
        string bookJson = JsonSerializer.Serialize(book);

        // ---------- СОЗДАНИЕ КОНВЕРТА ЗАПРОСА (RequestDto) ----------
        var request = new RequestDto
        {
            Operation = DictionaryOperation.Create,            // Операция: добавить
            Body = bookJson                                    // Тело: JSON книги
        };

        // ---------- СЕРИАЛИЗАЦИЯ ЗАПРОСА И ОТПРАВКА ----------
        string requestJson = JsonSerializer.Serialize(request);
        await client.SendAsync(requestJson);                   // Отправляем на сервер

        // ---------- ПОЛУЧЕНИЕ ОТВЕТА ОТ СЕРВЕРА ----------
        string responseJson = await client.ReceiveAsync();     // Читаем ответ
        var response = JsonSerializer.Deserialize<ResponseDto>(responseJson);

        // ---------- ВЫВОД РЕЗУЛЬТАТА ----------
        if (response != null)
        {
            Console.WriteLine($"\nСтатус: {response.Responce}");      // OK / BadRequest / NotFoundResource
            Console.WriteLine($"Сообщение: {response.Message}");      // Текст ответа от сервера
        }
        else
        {
            Console.WriteLine("Ошибка: сервер вернул некорректный ответ");
        }
    }

    /// <summary>
    /// Обработка команды READ (получение списка всех книг)
    /// </summary>
    static async Task HandleReadAsync(TcpClient client)
    {
        Console.WriteLine("\n--- СПИСОК ВСЕХ КНИГ ---");

        // ---------- СОЗДАНИЕ ЗАПРОСА ----------
        // Для чтения Body пустой, данные не нужны
        var request = new RequestDto
        {
            Operation = DictionaryOperation.Read,               // Операция: прочитать
            Body = string.Empty                                 // Пустое тело
        };

        // ---------- ОТПРАВКА ЗАПРОСА ----------
        string requestJson = JsonSerializer.Serialize(request);
        await client.SendAsync(requestJson);

        // ---------- ПОЛУЧЕНИЕ ОТВЕТА ----------
        string responseJson = await client.ReceiveAsync();
        var response = JsonSerializer.Deserialize<ResponseDto>(responseJson);

        // ---------- ПРОВЕРКА ОТВЕТА ----------
        if (response == null)
        {
            Console.WriteLine("Ошибка: пустой ответ от сервера");
            return;
        }

        // ---------- ОБРАБОТКА УСПЕШНОГО ОТВЕТА ----------
        if (response.Responce == DictionaryResponce.OK)
        {
            // Body содержит JSON список книг
            if (!string.IsNullOrEmpty(response.Body))
            {
                // Десериализуем JSON обратно в список книг
                var books = JsonSerializer.Deserialize<List<Book>>(response.Body);

                if (books != null && books.Count > 0)
                {
                    Console.WriteLine($"\n{response.Message}");          // "Найдено книг: X"
                    Console.WriteLine(new string('-', 50));              // Разделительная линия

                    foreach (var book in books)
                    {
                        Console.WriteLine(book.ToString());              // Вывод каждой книги
                    }
                    Console.WriteLine(new string('-', 50));
                }
                else
                {
                    Console.WriteLine("Библиотека пуста. Добавьте книги через пункт 1.");
                }
            }
            else
            {
                Console.WriteLine("Библиотека пуста. Добавьте книги через пункт 1.");
            }
        }
        else  // Если сервер вернул ошибку
        {
            Console.WriteLine($"\nОшибка: {response.Responce}");
            Console.WriteLine($"Сообщение: {response.Message}");
        }
    }

    /// <summary>
    /// Обработка команды UPDATE (обновление существующей книги)
    /// </summary>
    /// <remarks>
    /// ВНИМАНИЕ: Этот метод НЕ вызывает HandleReadAsync(), чтобы избежать закрытия соединения.
    /// Пользователь должен знать ID книги заранее (например, посмотрев список через пункт 2).
    /// </remarks>
    static async Task HandleUpdateAsync(TcpClient client)
    {
        Console.WriteLine("\n--- ОБНОВЛЕНИЕ КНИГИ ---");

        // ---------- ВВОД ID КНИГИ ДЛЯ ОБНОВЛЕНИЯ ----------
        Console.Write("Введите ID книги для обновления (сначала посмотрите список через пункт 2): ");
        if (!int.TryParse(Console.ReadLine(), out int id))
        {
            Console.WriteLine("Ошибка: ID должен быть числом");
            return;
        }

        // ---------- ВВОД НОВЫХ ДАННЫХ ----------
        Console.Write("Введите НОВОЕ название: ");
        string? name = Console.ReadLine();

        Console.Write("Введите НОВОГО автора: ");
        string? author = Console.ReadLine();

        Console.Write("Введите НОВОЕ описание: ");
        string? description = Console.ReadLine();

        // ---------- ВАЛИДАЦИЯ ----------
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(author))
        {
            Console.WriteLine("Ошибка: Название и автор не могут быть пустыми!");
            return;
        }

        // ---------- СОЗДАНИЕ ОБЪЕКТА КНИГИ С УКАЗАННЫМ ID ----------
        var book = new Book
        {
            Id = id,                               // Тот ID, который ввел пользователь
            Name = name,
            Author = author,
            Description = description ?? string.Empty
        };

        // ---------- ОТПРАВКА ЗАПРОСА НА ОБНОВЛЕНИЕ ----------
        string bookJson = JsonSerializer.Serialize(book);
        var request = new RequestDto
        {
            Operation = DictionaryOperation.Update,    // Операция: обновить
            Body = bookJson
        };

        string requestJson = JsonSerializer.Serialize(request);
        await client.SendAsync(requestJson);

        // ---------- ПОЛУЧЕНИЕ ОТВЕТА ----------
        string responseJson = await client.ReceiveAsync();
        var response = JsonSerializer.Deserialize<ResponseDto>(responseJson);

        // ---------- ВЫВОД РЕЗУЛЬТАТА ----------
        if (response != null)
        {
            Console.WriteLine($"\nСтатус: {response.Responce}");
            Console.WriteLine($"Сообщение: {response.Message}");
        }
    }

    /// <summary>
    /// Обработка команды DELETE (удаление книги)
    /// </summary>
    /// <remarks>
    /// ВНИМАНИЕ: Этот метод НЕ вызывает HandleReadAsync(), чтобы избежать закрытия соединения.
    /// Пользователь должен знать ID книги заранее (например, посмотрев список через пункт 2).
    /// </remarks>
    static async Task HandleDeleteAsync(TcpClient client)
    {
        Console.WriteLine("\n--- УДАЛЕНИЕ КНИГИ ---");

        // ---------- ВВОД ID ДЛЯ УДАЛЕНИЯ ----------
        Console.Write("Введите ID книги для удаления (сначала посмотрите список через пункт 2): ");
        if (!int.TryParse(Console.ReadLine(), out int id))
        {
            Console.WriteLine("Ошибка: ID должен быть числом");
            return;
        }

        // ---------- ДЛЯ УДАЛЕНИЯ ОТПРАВЛЯЕМ ТОЛЬКО ID ----------
        string idJson = JsonSerializer.Serialize(id);

        var request = new RequestDto
        {
            Operation = DictionaryOperation.Delete,     // Операция: удалить
            Body = idJson                               // Тело: JSON с ID
        };

        // ---------- ОТПРАВКА ЗАПРОСА ----------
        string requestJson = JsonSerializer.Serialize(request);
        await client.SendAsync(requestJson);

        // ---------- ПОЛУЧЕНИЕ ОТВЕТА ----------
        string responseJson = await client.ReceiveAsync();
        var response = JsonSerializer.Deserialize<ResponseDto>(responseJson);

        // ---------- ВЫВОД РЕЗУЛЬТАТА ----------
        if (response != null)
        {
            Console.WriteLine($"\nСтатус: {response.Responce}");
            Console.WriteLine($"Сообщение: {response.Message}");
        }
    }
}