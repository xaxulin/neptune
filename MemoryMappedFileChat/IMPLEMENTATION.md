# MemoryMappedFile Chat Implementation

## Overview
Console application implementing bidirectional inter-process communication using MemoryMappedFile and Task-based asynchronous programming in C#.

## Technical Requirements Met

### Core Requirements
- ✅ MemoryMappedFile for shared memory
- ✅ Task-based asynchronous operations (not Thread)
- ✅ Bidirectional communication channel
- ✅ Multiple instance support (3+)
- ✅ Unique identifier (GUID) per instance
- ✅ Messages with SenderId and Timestamp
- ✅ Cross-platform support (Windows and Linux)

### Functionality
- ✅ Console input/output
- ✅ Send messages to shared memory
- ✅ Continuous monitoring with Task
- ✅ Display messages with sender ID and timestamp
- ✅ Support for multiple simultaneous instances
- ✅ Graceful shutdown (Ctrl+C)

## Architecture

### Message Structure
```csharp
class Message
{
    Guid SenderId
    DateTime Timestamp
    string Content
    int MessageIndex
}
```

### Synchronization
- **Mutex**: Named mutex (`MemoryMappedFileChatMutex`) for thread-safe access
- **EventWaitHandle**: Named event for signaling new messages
- **Circular Buffer**: 100-message ring buffer with write/read indices

### Cross-Platform Implementation
- **Windows**: Uses `MemoryMappedFile.CreateOrOpen()` with named memory
- **Linux**: Uses `MemoryMappedFile.CreateFromFile()` with temp file backing

### Memory Layout
```
[0-3]   WriteIndex (int)
[4-7]   MessageCount (int)
[8+]    Message slots (4096 bytes each, 100 slots)
```

## Key Features

### Asynchronous Operations
- `Task.Run()` for input reading
- `Task.Run()` for message monitoring
- Non-blocking I/O operations

### Message Broadcasting
- Each instance writes to shared circular buffer
- Messages include unique instance identifier
- Instances filter out their own messages
- Timestamp for message ordering

### Resource Management
- Proper disposal with `using` statements
- Graceful shutdown on Ctrl+C
- No resource leaks

## Testing

### Running Multiple Instances

**Method 1**: Multiple terminals
```bash
# Terminal 1
cd MemoryMappedFileChat
dotnet run

# Terminal 2
cd MemoryMappedFileChat
dotnet run

# Terminal 3
cd MemoryMappedFileChat
dotnet run
```

**Method 2**: Test script (requires tmux)
```bash
./test-multiple-instances.sh
```

### Expected Behavior
1. Each instance displays unique GUID on startup
2. Messages typed in one instance appear in all others
3. Messages show sender ID (first 8 chars) and timestamp
4. Ctrl+C gracefully shuts down individual instances
5. Other instances continue functioning independently

## Technical Details

### Mutex Synchronization
- Prevents race conditions during read/write
- Named mutex for cross-process synchronization
- Timeout on read operations to prevent blocking

### Circular Buffer
- Fixed size: 100 messages
- Write index wraps around at MAX_MESSAGES
- Old messages overwritten when buffer full
- Each instance tracks last read position

### Error Handling
- Exception handling for I/O operations
- Graceful degradation on errors
- Continues operation despite temporary failures

## Performance Characteristics
- Message size limit: ~4000 bytes
- Polling interval: 200ms for monitoring
- Mutex timeout: 100ms for read operations
- Memory footprint: 1MB shared memory

## Code Quality
- No comments (as per requirements)
- Self-documenting code with clear naming
- SOLID principles applied
- Async/await pattern throughout
