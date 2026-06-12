// Server/TcpServer.cs
// Основной класс TCP-сервера
// РЕАЛИЗУЕТ: прослушивание порта, прием подключений, чтение/отправка данных, обработку запросов

using System.Net;           // IPEndPoint, IPAddress
using System.Net.Sockets;   // Socket, работа с сокетами
using System.Text;          // Encoding.UTF8 для преобразования байтов в строки и обратно
using System.Text.Json;     // JsonSerializer - для преобразования JSON ↔ объекты C#
using Core;                 // Наши классы: Book, RequestDto, ResponseDto, DictionaryOperation, DictionaryResponce

namespace Server;           // Пространство имен Server

/// <summary>
/// Класс TCP-сервера, который обрабатывает запросы клиентов
/// Реализует IDisposable для корректного освобождения ресурсов (сокетов)
/// </summary>
public class TcpServer : IDisposable
{
    // ========== ПОЛЯ КЛАССА (хранят состояние сервера) ==========

    /// <summary>
    /// Серверный сокет - "дверь", через которую клиенты подключаются
    /// private - доступен только внутри этого класса
    /// readonly - инициализируется в конструкторе и больше не меняется
    /// </summary>
    private readonly Socket _serverSocket;

    /// <summary>
    /// Клиентский сокет - временное соединение с текущим клиентом
    /// После обработки запроса этот сокет закрывается и освобождается
    /// </summary>
    private Socket? _clientSocket;

    /// <summary>
    /// Размер буфера для приема данных (1024 байта = 1 КБ)
    /// const - это константа, значение не может быть изменено
    /// </summary>
    private const int BufferSize = 1024;

    /// <summary>
    /// СТАТИЧЕСКИЙ СПИСОК КНИГ - хранилище данных
    /// static означает, что список существует в единственном экземпляре для всего сервера
    /// Все подключения клиентов работают с одним и тем же списком
    /// </summary>
    private static readonly List<Book> _books = new List<Book>();

    /// <summary>
    /// Счетчик для генерации новых ID книг
    /// static - один для всех клиентов
    /// </summary>
    private static int _nextId = 1;

    // ========== КОНСТРУКТОР ==========

    /// <summary>
    /// Конструктор сервера
    /// </summary>
    /// <param name="endPoint">Конечная точка (IP-адрес и порт), например 127.0.0.1:8888</param>
    /// <param name="backlog">Размер очереди ожидающих подключений</param>
    public TcpServer(EndPoint endPoint, int backlog)
    {
        // Создаем серверный сокет: IPv4, потоковый (TCP)
        _serverSocket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);

        // Привязываем сокет к адресу (IP + порт)
        _serverSocket.Bind(endPoint);

        // Начинаем слушать входящие подключения
        _serverSocket.Listen(backlog);

        Console.WriteLine($"Сервер запущен на {endPoint}");
        Console.WriteLine($"Ожидание подключений...");
    }

    // ========== ПУБЛИЧНЫЙ МЕТОД ЗАПУСКА ==========

    /// <summary>
    /// Основной метод работы сервера (бесконечный цикл)
    /// </summary>
    public async Task RunAsync()
    {
        try
        {
            while (true)
            {
                await ReceiveAndProcessAsync();
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Критическая ошибка сервера: {ex.Message}");
        }
    }

    // ========== ОСНОВНОЙ МЕТОД ОБРАБОТКИ КЛИЕНТА ==========

    /// <summary>
    /// Принимает подключение, читает запрос, обрабатывает, отправляет ответ
    /// </summary>
    private async Task ReceiveAndProcessAsync()
    {
        try
        {
            // 1. Ожидаем подключения клиента
            _clientSocket = await _serverSocket.AcceptAsync();
            Console.WriteLine($"Клиент подключился: {_clientSocket.RemoteEndPoint}");

            // 2. Читаем данные от клиента
            var requestDto = await ReadRequestAsync(_clientSocket);
            Console.WriteLine($"Получена операция: {requestDto.Operation}");

            // 3. Обрабатываем запрос в зависимости от типа операции
            ResponseDto response;
            switch (requestDto.Operation)
            {
                case DictionaryOperation.Create:
                    response = await HandleCreateAsync(requestDto);
                    break;
                case DictionaryOperation.Read:
                    response = HandleRead();
                    break;
                case DictionaryOperation.Update:
                    response = await HandleUpdateAsync(requestDto);
                    break;
                case DictionaryOperation.Delete:
                    response = await HandleDeleteAsync(requestDto);
                    break;
                default:
                    response = new ResponseDto
                    {
                        Responce = DictionaryResponce.BadRequest,
                        Message = "Неизвестная операция"
                    };
                    break;
            }

            // 4. Отправляем ответ клиенту
            await SendResponseAsync(_clientSocket, response);

            // 5. Закрываем соединение с этим клиентом
            _clientSocket.Dispose();
            _clientSocket = null;
            Console.WriteLine("Соединение с клиентом закрыто\n");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Ошибка при обработке клиента: {ex.Message}");
            if (_clientSocket != null)
            {
                try
                {
                    var errorResponse = new ResponseDto
                    {
                        Responce = DictionaryResponce.BadRequest,
                        Message = $"Внутренняя ошибка сервера: {ex.Message}"
                    };
                    await SendResponseAsync(_clientSocket, errorResponse);
                    _clientSocket.Dispose();
                    _clientSocket = null;
                }
                catch { /* Клиент уже закрыт */ }
            }
        }
    }

    // ========== МЕТОДЫ ЧТЕНИЯ ЗАПРОСА ==========

    /// <summary>
    /// Читает данные от клиента из сокета и преобразует в RequestDto
    /// </summary>
    private async Task<RequestDto> ReadRequestAsync(Socket clientSocket)
    {
        int readBytes;
        var buffer = new byte[BufferSize];
        var requestBuilder = new StringBuilder();

        do
        {
            readBytes = await clientSocket.ReceiveAsync(buffer);
            var requestChunk = Encoding.UTF8.GetString(buffer, 0, readBytes);
            requestBuilder.Append(requestChunk);
        }
        while (readBytes > 0);

        var requestString = requestBuilder.ToString();
        Console.WriteLine($"Получен JSON запрос: {requestString}");

        var requestDto = JsonSerializer.Deserialize<RequestDto>(requestString);

        if (requestDto == null)
        {
            throw new InvalidOperationException("Не удалось десериализовать запрос");
        }

        return requestDto;
    }

    // ========== МЕТОДЫ ОТПРАВКИ ОТВЕТА ==========

    /// <summary>
    /// Отправляет ответ клиенту в виде JSON
    /// </summary>
    private async Task SendResponseAsync(Socket clientSocket, ResponseDto response)
    {
        var responseJson = JsonSerializer.Serialize(response);
        Console.WriteLine($"Отправка ответа: {responseJson}");

        var responseBytes = Encoding.UTF8.GetBytes(responseJson);
        await clientSocket.SendAsync(responseBytes);

        // Сигнализируем клиенту, что отправка завершена
        clientSocket.Shutdown(SocketShutdown.Send);
    }

    // ========== БИЗНЕС-ЛОГИКА (CRUD операции) ==========

    /// <summary>
    /// Обработка операции CREATE (добавление книги)
    /// </summary>
    private Task<ResponseDto> HandleCreateAsync(RequestDto requestDto)
    {
        try
        {
            var book = JsonSerializer.Deserialize<Book>(requestDto.Body);

            // Валидация
            var validationResult = ValidateBook(book);
            if (!validationResult.IsValid)
            {
                return Task.FromResult(new ResponseDto
                {
                    Responce = DictionaryResponce.BadRequest,
                    Message = validationResult.ErrorMessage
                });
            }

            // book не может быть null после валидации, но для компилятора добавим проверку
            if (book == null)
            {
                return Task.FromResult(new ResponseDto
                {
                    Responce = DictionaryResponce.BadRequest,
                    Message = "Книга не может быть null"
                });
            }

            // Проверка уникальности ID (если клиент прислал ID)
            if (book.Id != 0 && _books.Any(b => b.Id == book.Id))
            {
                return Task.FromResult(new ResponseDto
                {
                    Responce = DictionaryResponce.BadRequest,
                    Message = $"Книга с ID={book.Id} уже существует"
                });
            }

            // Присваиваем новый ID и добавляем
            book.Id = _nextId++;
            _books.Add(book);

            return Task.FromResult(new ResponseDto
            {
                Responce = DictionaryResponce.OK,
                Message = $"Книга \"{book.Name}\" успешно добавлена. ID={book.Id}"
            });
        }
        catch (JsonException ex)
        {
            return Task.FromResult(new ResponseDto
            {
                Responce = DictionaryResponce.BadRequest,
                Message = $"Ошибка формата JSON: {ex.Message}"
            });
        }
        catch (Exception ex)
        {
            return Task.FromResult(new ResponseDto
            {
                Responce = DictionaryResponce.BadRequest,
                Message = $"Ошибка при добавлении книги: {ex.Message}"
            });
        }
    }

    /// <summary>
    /// Обработка операции READ (получение всех книг)
    /// </summary>
    private ResponseDto HandleRead()
    {
        var booksJson = JsonSerializer.Serialize(_books);

        return new ResponseDto
        {
            Responce = DictionaryResponce.OK,
            Message = $"Найдено книг: {_books.Count}",
            Body = booksJson
        };
    }

    /// <summary>
    /// Обработка операции UPDATE (обновление книги)
    /// </summary>
    private Task<ResponseDto> HandleUpdateAsync(RequestDto requestDto)
    {
        try
        {
            var book = JsonSerializer.Deserialize<Book>(requestDto.Body);

            // Валидация
            var validationResult = ValidateBook(book);
            if (!validationResult.IsValid)
            {
                return Task.FromResult(new ResponseDto
                {
                    Responce = DictionaryResponce.BadRequest,
                    Message = validationResult.ErrorMessage
                });
            }

            if (book == null)
            {
                return Task.FromResult(new ResponseDto
                {
                    Responce = DictionaryResponce.BadRequest,
                    Message = "Книга не может быть null"
                });
            }

            // Поиск существующей книги
            var existingBook = _books.FirstOrDefault(b => b.Id == book.Id);
            if (existingBook == null)
            {
                return Task.FromResult(new ResponseDto
                {
                    Responce = DictionaryResponce.NotFoundResource,
                    Message = $"Книга с ID={book.Id} не найдена"
                });
            }

            // Обновление данных
            existingBook.Name = book.Name;
            existingBook.Author = book.Author;
            existingBook.Description = book.Description;

            return Task.FromResult(new ResponseDto
            {
                Responce = DictionaryResponce.OK,
                Message = $"Книга с ID={book.Id} успешно обновлена"
            });
        }
        catch (JsonException ex)
        {
            return Task.FromResult(new ResponseDto
            {
                Responce = DictionaryResponce.BadRequest,
                Message = $"Ошибка формата JSON: {ex.Message}"
            });
        }
        catch (Exception ex)
        {
            return Task.FromResult(new ResponseDto
            {
                Responce = DictionaryResponce.BadRequest,
                Message = $"Ошибка при обновлении книги: {ex.Message}"
            });
        }
    }

    /// <summary>
    /// Обработка операции DELETE (удаление книги)
    /// </summary>
    private Task<ResponseDto> HandleDeleteAsync(RequestDto requestDto)
    {
        try
        {
            var id = JsonSerializer.Deserialize<int>(requestDto.Body);

            if (id <= 0)
            {
                return Task.FromResult(new ResponseDto
                {
                    Responce = DictionaryResponce.BadRequest,
                    Message = "ID должен быть больше 0"
                });
            }

            var book = _books.FirstOrDefault(b => b.Id == id);
            if (book == null)
            {
                return Task.FromResult(new ResponseDto
                {
                    Responce = DictionaryResponce.NotFoundResource,
                    Message = $"Книга с ID={id} не найдена"
                });
            }

            _books.Remove(book);

            return Task.FromResult(new ResponseDto
            {
                Responce = DictionaryResponce.OK,
                Message = $"Книга \"{book.Name}\" с ID={id} успешно удалена"
            });
        }
        catch (JsonException ex)
        {
            return Task.FromResult(new ResponseDto
            {
                Responce = DictionaryResponce.BadRequest,
                Message = $"Ошибка формата JSON (ожидался ID): {ex.Message}"
            });
        }
        catch (Exception ex)
        {
            return Task.FromResult(new ResponseDto
            {
                Responce = DictionaryResponce.BadRequest,
                Message = $"Ошибка при удалении книги: {ex.Message}"
            });
        }
    }

    /// <summary>
    /// ВАЛИДАЦИЯ данных книги
    /// </summary>
    private (bool IsValid, string ErrorMessage) ValidateBook(Book? book)
    {
        if (book == null)
        {
            return (false, "Книга не может быть пустой (null)");
        }

        if (string.IsNullOrWhiteSpace(book.Name))
        {
            return (false, "Название книги не может быть пустым");
        }
        if (book.Name.Length > 100)
        {
            return (false, "Название книги не может быть длиннее 100 символов");
        }

        if (string.IsNullOrWhiteSpace(book.Author))
        {
            return (false, "Автор не может быть пустым");
        }
        if (book.Author.Length > 50)
        {
            return (false, "Имя автора не может быть длиннее 50 символов");
        }

        if (book.Description != null && book.Description.Length > 500)
        {
            return (false, "Описание не может быть длиннее 500 символов");
        }

        return (true, string.Empty);
    }

    // ========== ОСВОБОЖДЕНИЕ РЕСУРСОВ ==========

    public void Dispose()
    {
        _serverSocket?.Dispose();
        _clientSocket?.Dispose();
    }
}