using System.IO.MemoryMappedFiles;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;

class Program
{
    private const string MMF_NAME = "MemoryMappedFileChat";
    private const string EVENT_NAME = "MemoryMappedFileChatEvent";
    private const string MUTEX_NAME = "MemoryMappedFileChatMutex";
    private const int MMF_SIZE = 1024 * 1024;
    private const int MAX_MESSAGES = 100;
    
    private static readonly Guid _instanceId = Guid.NewGuid();
    private static bool _running = true;
    private static int _lastReadIndex = 0;
    private static readonly string _mmfFilePath = Path.Combine(Path.GetTempPath(), "MemoryMappedFileChat.dat");

    static async Task Main(string[] args)
    {
        Console.CancelKeyPress += (sender, e) =>
        {
            e.Cancel = true;
            _running = false;
        };

        Console.WriteLine($"Instance ID: {_instanceId}");
        Console.WriteLine("Type messages and press Enter to send. Press Ctrl+C to exit.");
        Console.WriteLine(new string('-', 60));

        var monitorTask = Task.Run(MonitorMessages);
        var inputTask = Task.Run(ReadInput);

        await Task.WhenAny(monitorTask, inputTask);
        _running = false;

        await Task.WhenAll(monitorTask, inputTask);
        
        Console.WriteLine("\nShutting down gracefully...");
    }

    static async Task ReadInput()
    {
        while (_running)
        {
            var input = await Task.Run(() =>
            {
                try
                {
                    return Console.ReadLine();
                }
                catch
                {
                    return null;
                }
            });

            if (input == null || !_running)
                break;

            if (!string.IsNullOrWhiteSpace(input))
            {
                SendMessage(input);
            }
        }
    }

    static async Task MonitorMessages()
    {
        await Task.Delay(100);
        
        while (_running)
        {
            try
            {
                ReadMessages();
                await Task.Delay(200);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error monitoring messages: {ex.Message}");
                await Task.Delay(1000);
            }
        }
    }

    static MemoryMappedFile GetOrCreateMemoryMappedFile()
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            return MemoryMappedFile.CreateOrOpen(MMF_NAME, MMF_SIZE);
        }
        else
        {
            if (!File.Exists(_mmfFilePath))
            {
                using var fs = new FileStream(_mmfFilePath, FileMode.Create, FileAccess.ReadWrite, FileShare.ReadWrite);
                fs.SetLength(MMF_SIZE);
            }
            
            return MemoryMappedFile.CreateFromFile(
                _mmfFilePath,
                FileMode.Open,
                MMF_NAME,
                MMF_SIZE,
                MemoryMappedFileAccess.ReadWrite);
        }
    }

    static void SendMessage(string content)
    {
        try
        {
            using var mutex = new Mutex(false, MUTEX_NAME);
            mutex.WaitOne();

            try
            {
                using var mmf = GetOrCreateMemoryMappedFile();
                using var accessor = mmf.CreateViewAccessor();

                var header = ReadHeader(accessor);
                
                if (header.MessageCount >= MAX_MESSAGES)
                {
                    header.MessageCount = 0;
                    header.WriteIndex = 0;
                }

                var message = new Message
                {
                    SenderId = _instanceId,
                    Timestamp = DateTime.Now,
                    Content = content,
                    MessageIndex = header.WriteIndex
                };

                var position = GetMessagePosition(header.WriteIndex);
                WriteMessage(accessor, position, message);

                header.WriteIndex = (header.WriteIndex + 1) % MAX_MESSAGES;
                header.MessageCount = Math.Min(header.MessageCount + 1, MAX_MESSAGES);
                WriteHeader(accessor, header);

                using var eventWaitHandle = new EventWaitHandle(false, EventResetMode.AutoReset, EVENT_NAME);
                eventWaitHandle.Set();
            }
            finally
            {
                mutex.ReleaseMutex();
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error sending message: {ex.Message}");
        }
    }

    static void ReadMessages()
    {
        try
        {
            using var mutex = new Mutex(false, MUTEX_NAME);
            if (!mutex.WaitOne(100))
                return;

            try
            {
                using var mmf = GetOrCreateMemoryMappedFile();
                using var accessor = mmf.CreateViewAccessor();

                var header = ReadHeader(accessor);

                if (header.MessageCount == 0)
                    return;

                var startIndex = _lastReadIndex;
                var currentIndex = header.WriteIndex == 0 ? header.MessageCount - 1 : header.WriteIndex - 1;

                if (_lastReadIndex == 0 && header.MessageCount > 0)
                {
                    _lastReadIndex = currentIndex + 1;
                    return;
                }

                var messagesToRead = new List<Message>();
                var readIndex = _lastReadIndex;

                while (readIndex != (currentIndex + 1) % MAX_MESSAGES && readIndex < _lastReadIndex + header.MessageCount)
                {
                    var actualIndex = readIndex % MAX_MESSAGES;
                    var position = GetMessagePosition(actualIndex);
                    var message = ReadMessage(accessor, position);

                    if (message != null && message.SenderId != _instanceId && message.MessageIndex == actualIndex)
                    {
                        messagesToRead.Add(message);
                    }

                    readIndex++;
                    
                    if (readIndex >= MAX_MESSAGES * 2)
                        break;
                }

                _lastReadIndex = (currentIndex + 1) % MAX_MESSAGES;

                foreach (var message in messagesToRead)
                {
                    Console.WriteLine($"\n[{message.Timestamp:HH:mm:ss}] From {message.SenderId.ToString().Substring(0, 8)}: {message.Content}");
                }
            }
            finally
            {
                mutex.ReleaseMutex();
            }
        }
        catch (Exception)
        {
        }
    }

    static SharedMemoryHeader ReadHeader(MemoryMappedViewAccessor accessor)
    {
        var writeIndex = accessor.ReadInt32(0);
        var messageCount = accessor.ReadInt32(4);

        return new SharedMemoryHeader
        {
            WriteIndex = writeIndex,
            MessageCount = messageCount
        };
    }

    static void WriteHeader(MemoryMappedViewAccessor accessor, SharedMemoryHeader header)
    {
        accessor.Write(0, header.WriteIndex);
        accessor.Write(4, header.MessageCount);
    }

    static int GetMessagePosition(int index)
    {
        return 8 + (index * 4096);
    }

    static void WriteMessage(MemoryMappedViewAccessor accessor, int position, Message message)
    {
        var json = JsonSerializer.Serialize(message);
        var bytes = Encoding.UTF8.GetBytes(json);
        
        if (bytes.Length > 4000)
        {
            bytes = bytes.Take(4000).ToArray();
        }

        accessor.Write(position, bytes.Length);
        accessor.WriteArray(position + 4, bytes, 0, bytes.Length);
    }

    static Message? ReadMessage(MemoryMappedViewAccessor accessor, int position)
    {
        try
        {
            var length = accessor.ReadInt32(position);
            
            if (length <= 0 || length > 4000)
                return null;

            var bytes = new byte[length];
            accessor.ReadArray(position + 4, bytes, 0, length);
            
            var json = Encoding.UTF8.GetString(bytes);
            return JsonSerializer.Deserialize<Message>(json);
        }
        catch
        {
            return null;
        }
    }
}

class SharedMemoryHeader
{
    public int WriteIndex { get; set; }
    public int MessageCount { get; set; }
}

class Message
{
    public Guid SenderId { get; set; }
    public DateTime Timestamp { get; set; }
    public string Content { get; set; } = string.Empty;
    public int MessageIndex { get; set; }
}
