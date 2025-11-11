#!/bin/bash

echo "Starting MemoryMappedFile Chat - Multiple Instance Test"
echo "=========================================================="
echo ""
echo "This script demonstrates running multiple instances."
echo "Open multiple terminals and run: dotnet run"
echo ""
echo "Or run this script to see a simple demo (requires tmux):"
echo ""

if command -v tmux &> /dev/null; then
    echo "Launching 2 instances in tmux..."
    tmux new-session -d -s mmfchat1 "cd $(pwd) && dotnet run"
    tmux new-session -d -s mmfchat2 "cd $(pwd) && dotnet run"
    echo "Instances started in tmux sessions: mmfchat1, mmfchat2"
    echo "Attach to them with: tmux attach -t mmfchat1"
    echo "List sessions with: tmux ls"
    echo "Kill sessions with: tmux kill-session -t mmfchat1"
else
    echo "tmux not found. Please run 'dotnet run' in multiple terminals manually."
fi
