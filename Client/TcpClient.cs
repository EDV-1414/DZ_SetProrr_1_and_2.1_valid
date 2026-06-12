// Client/TcpClient.cs
// ============================================================================
// КЛАСС TCP-КЛИЕНТА
// Отвечает за подключение к серверу, отправку и получение данных
// ============================================================================

using System.Net.Sockets;   // Пространство имен для работы с сокетами (Socket, TcpClient и т.д.)
using System.Text;          // Пространство имен для работы с кодировками (Encoding.UTF8)

namespace Client;           // Пространство имен Client (должно совпадать с Program.cs)

/// <summary>
/// Класс TCP-клиента для подключения к серверу и обмена данными
/// Реализует интерфейс IDisposable для корректного закрытия соединения
/// IDisposable требует реализации метода Dispose(), который вызывается при использовании using
/// </summary>
public class TcpClient : IDisposable
{
    // ========== ПОЛЯ КЛАССА (приватные, хранят состояние) ==========

    /// <summary>
    /// Сокет клиента - основное средство связи с сервером
    /// private - доступен только внутри этого класса
    /// readonly - инициализируется в конструкторе и больше не меняется
    /// Socket? - знак вопроса означает "может быть null" (но у нас не будет)
    /// </summary>
    private readonly Socket _socket;

    /// <summary>
    /// Адрес сервера (строка, например "127.0.0.1" или "localhost")
    /// </summary>
    private readonly string _address;

    /// <summary>
    /// Порт сервера (число, например 8888)
    /// </summary>
    private readonly int _port;

    /// <summary>
    /// Размер буфера для приема данных (1024 байта = 1 килобайт)
    /// const - это константа, ее значение нельзя изменить после компиляции
    /// private - только внутри этого класса
    /// </summary>
    private const int BufferSize = 1024;

    // ========== КОНСТРУКТОР ==========

    /// <summary>
    /// Конструктор - создает объект клиента, но НЕ открывает соединение
    /// </summary>
    /// <param name="address">IP-адрес сервера (например, "127.0.0.1")</param>
    /// <param name="port">Порт сервера (например, 8888)</param>
    public TcpClient(string address, int port)
    {
        // Сохраняем адрес и порт в поля класса (чтобы использовать потом)
        _port = port;
        _address = address;

        // Создаем сокет:
        // AddressFamily.InterNetwork = IPv4 (например, 192.168.1.1)
        // SocketType.Stream = потоковый сокет (для TCP)
        // ProtocolType.Tcp = протокол TCP
        _socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
    }

    // ========== ПУБЛИЧНЫЕ МЕТОДЫ (доступны из Program.cs) ==========

    /// <summary>
    /// Открывает соединение с сервером
    /// async - метод может выполняться асинхронно (не блокирует поток)
    /// Task - возвращаемый тип для асинхронного метода без возвращаемого значения
    /// </summary>
    public async Task OpenConnectionAsync()
    {
        // ConnectAsync - асинхронно подключается к серверу по указанному адресу и порту
        // await - ждем завершения операции, но не блокируем поток
        await _socket.ConnectAsync(_address, _port);
    }

    /// <summary>
    /// Отправляет строку на сервер
    /// </summary>
    /// <param name="request">Отправляемая строка (обычно JSON)</param>
    public async Task SendAsync(string request)
    {
        // ШАГ 1: Преобразуем строку в байты
        // Encoding.UTF8.GetBytes() - превращает строку в массив байтов в кодировке UTF-8
        // Например: "Hello" -> [72, 101, 108, 108, 111]
        var requestBytes = Encoding.UTF8.GetBytes(request);

        // ШАГ 2: Отправляем байты на сервер
        // SendAsync - асинхронная отправка данных
        await _socket.SendAsync(requestBytes);

        // ШАГ 3: Сигнализируем серверу, что отправка закончена
        // SocketShutdown.Send - запрещает дальнейшую отправку через этот сокет
        // Это важно, чтобы серверный ReceiveAsync понял, что данных больше не будет
        _socket.Shutdown(SocketShutdown.Send);
    }

    /// <summary>
    /// Получает строку от сервера
    /// </summary>
    /// <returns>Полученная строка (обычно JSON)</returns>
    public async Task<string> ReceiveAsync()
    {
        // Переменная для хранения количества прочитанных байт
        int readBytes;

        // Буфер для временного хранения прочитанных байт
        var buffer = new byte[BufferSize];

        // StringBuilder для эффективной сборки строки из частей
        // Обычный string + string создает новый объект, StringBuilder - нет
        var responseBuilder = new StringBuilder();

        // Читаем данные, пока сервер не закроет соединение
        // readBytes > 0 означает "есть данные"
        // когда readBytes == 0, сервер закрыл отправку
        do
        {
            // ReceiveAsync - читает данные из сокета
            // Возвращает количество реально прочитанных байт
            readBytes = await _socket.ReceiveAsync(buffer);

            // Преобразуем байты в строку (UTF-8)
            // buffer - откуда читаем
            // 0 - начиная с первого байта
            // readBytes - сколько байт реально прочитали
            var response = Encoding.UTF8.GetString(buffer, 0, readBytes);

            // Добавляем прочитанную часть к общему сообщению
            responseBuilder.Append(response);
        }
        while (readBytes > 0);  // Пока есть данные - продолжаем

        // Возвращаем собранную строку
        return responseBuilder.ToString();
    }

    // ========== МЕТОД ОСВОБОЖДЕНИЯ РЕСУРСОВ (IDisposable) ==========

    /// <summary>
    /// Освобождает ресурсы (закрывает сокет)
    /// Этот метод автоматически вызывается при использовании using
    /// </summary>
    public void Dispose()
    {
        // ?. - оператор условного доступа (вызываем Dispose, только если _socket не null)
        _socket?.Dispose();
    }
}
