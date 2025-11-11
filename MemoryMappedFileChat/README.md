# MemoryMappedFile Chat Application

Console application that uses MemoryMappedFile and Task for bidirectional communication between multiple instances.

## Features

- Bidirectional communication between multiple application instances
- Uses MemoryMappedFile for shared memory
- Task-based asynchronous operations
- Unique identifier (GUID) for each instance
- Messages contain sender ID and timestamp
- Supports multiple concurrent instances
- Graceful shutdown with Ctrl+C

## Building

```bash
cd MemoryMappedFileChat
dotnet build
```

## Running

Open multiple terminal windows and run:

```bash
dotnet run
```

Each instance will display its unique ID and allow you to send/receive messages.

## Usage

1. Type a message and press Enter to send it to all other instances
2. Messages from other instances will appear automatically
3. Press Ctrl+C to gracefully shutdown

## Architecture

- **MemoryMappedFile**: Shared memory for inter-process communication
- **Mutex**: Synchronization for thread-safe access
- **EventWaitHandle**: Signaling new messages
- **Task**: Asynchronous input and monitoring operations
- **Message Structure**: SenderId (GUID), Timestamp, Content, MessageIndex
