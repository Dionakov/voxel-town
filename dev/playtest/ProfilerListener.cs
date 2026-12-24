using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// Stands in for the editor's debugger: the game connects here (--remote-debug), and this asks
/// it for the data of the editor's Profiler tab. Started by playtest.sh --profile.
/// The message format is Godot's internal one (checked with 4.7) and can change between versions.
/// </summary>
public partial class ProfilerListener : SceneTree
{
    private const int MaxFunctions = 512;
    private const int ShownFunctions = 25;
    private const int MainThreadId = 1;
    private const int ConnectionTimeoutMsec = 20_000;
    private const int PacketBufferBytes = 8 << 20;
    /// <summary>Layout of a "servers:profile_frame" message.</summary>
    private const int FrameTimeIndex = 1;
    private const int ProcessTimeIndex = 2;
    private const int PhysicsTimeIndex = 3;
    private const int ServerCountIndex = 6;
    private const int ValuesPerFunction = 5;

    public class FunctionCost
    {
        public int Calls { get; set; }
        public double OwnSeconds { get; set; }
        public double TotalSeconds { get; set; }
    }

    private readonly TcpServer _server = new();
    private StreamPeerTcp? _connection;
    private readonly PacketPeerStream _packets = new();
    private readonly Dictionary<int, string> _functionNames = [];
    private readonly Dictionary<int, FunctionCost> _functionCosts = [];
    private int _frameCount;
    private double _frameSeconds;
    private double _processSeconds;
    private double _physicsSeconds;

    public override void _Initialize()
    {
        _packets.InputBufferMaxSize = PacketBufferBytes;
        Error error = _server.Listen(0, "127.0.0.1");
        if (error != Error.Ok)
        {
            GD.PrintErr($"Can't listen for the game: {error}");
            Quit(1);
            return;
        }
        // playtest.sh waits for this line.
        GD.Print($"LISTENING {_server.GetLocalPort()}");
    }

    public override bool _Process(double delta)
    {
        if (_connection == null)
        {
            if (_server.IsConnectionAvailable())
            {
                _connection = _server.TakeConnection();
                _packets.StreamPeer = _connection;
            }
            else if ((long)Time.GetTicksMsec() > ConnectionTimeoutMsec)
            {
                GD.PrintErr("The game didn't connect");
                Quit(1);
            }
            return false;
        }
        _connection.Poll();
        while (_packets.GetAvailablePacketCount() > 0)
        {
            Variant message = _packets.GetVar();
            if (message.VariantType == Variant.Type.Array && message.AsGodotArray().Count == 3)
            {
                HandleMessage((string)message.AsGodotArray()[0], (int)message.AsGodotArray()[1], (Godot.Collections.Array)message.AsGodotArray()[2]);
            }
        }
        if (_connection.GetStatus() != StreamPeerSocket.Status.Connected)
        {
            PrintReport();
            return true;
        }
        return false;
    }

    private void HandleMessage(string messageName, int threadId, Godot.Collections.Array data)
    {
        switch (messageName)
        {
            case "playtest:start":
                Send("profiler:servers", MainThreadId, [true, new Godot.Collections.Array { MaxFunctions, false }]);
                break;
            case "playtest:stop":
                Send("profiler:servers", MainThreadId, [false, new Godot.Collections.Array()]);
                break;
            case "servers:function_signature":
                _functionNames[(int)data[1]] = (string)data[0];
                break;
            case "servers:profile_frame":
                AddFrame(data);
                break;
            case "debug_enter":
                // A script error pauses the game, as it does in the editor. Tell the game to continue.
                Send("continue", threadId, []);
                break;
        }
    }

    private void Send(string messageName, int threadId, Godot.Collections.Array data)
    {
        _packets.PutVar(new Godot.Collections.Array { messageName, threadId, data });
    }

    private void AddFrame(Godot.Collections.Array data)
    {
        _frameCount += 1;
        _frameSeconds += (double)data[FrameTimeIndex];
        _processSeconds += (double)data[ProcessTimeIndex];
        _physicsSeconds += (double)data[PhysicsTimeIndex];
        // Skip the data of the engine servers. Each has a name, a number of values, then the values.
        int index = ServerCountIndex + 1;
        for (int serverIndex = 0; serverIndex < (int)data[ServerCountIndex]; serverIndex++)
        {
            index += 2 + (int)data[index + 1];
        }
        int functionEnd = index + 1 + (int)data[index];
        index += 1;
        while (index < functionEnd)
        {
            int functionId = (int)data[index];
            if (!_functionCosts.TryGetValue(functionId, out FunctionCost? cost))
            {
                cost = new FunctionCost();
                _functionCosts[functionId] = cost;
            }
            cost.Calls += (int)data[index + 1];
            cost.OwnSeconds += (double)data[index + 2];
            cost.TotalSeconds += (double)data[index + 3];
            index += ValuesPerFunction;
        }
    }

    private void PrintReport()
    {
        if (_frameCount == 0)
        {
            GD.Print("PROFILE: no data received");
            return;
        }
        GD.Print($"PROFILE {_frameCount} frames, average: frame {ToMsPerFrame(_frameSeconds):F2} ms, process {ToMsPerFrame(_processSeconds):F2} ms, physics {ToMsPerFrame(_physicsSeconds):F2} ms");
        GD.Print("Script functions by total time. Worker threads are included, so a time can exceed the frame's.");
        GD.Print($"{"total ms/f",10} {"own ms/f",10} {"calls",10}  {"function"}");
        List<int> functionIds = [.. _functionCosts.Keys];
        functionIds.Sort((a, b) => _functionCosts[b].TotalSeconds.CompareTo(_functionCosts[a].TotalSeconds));
        foreach (int functionId in functionIds.Take(ShownFunctions))
        {
            FunctionCost cost = _functionCosts[functionId];
            GD.Print($"{ToMsPerFrame(cost.TotalSeconds),10:F3} {ToMsPerFrame(cost.OwnSeconds),10:F3} {cost.Calls,10}  {_functionNames.GetValueOrDefault(functionId, functionId.ToString())}");
        }
    }

    private double ToMsPerFrame(double seconds) => seconds * 1000.0 / _frameCount;
}
