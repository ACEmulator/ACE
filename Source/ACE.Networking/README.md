# ACE.Networking

The network protocol of Asheron's Call for a server and for a client: UDP packets with checksums,
acknowledgement and retransmission, messages in fragments, and a definition for every game message.
`Common` is for both roles, `Server` and `Client` for one each. ACE.Server sends and receives
through it since branch `server-migration`: `NetworkManager` owns a `NetworkServer`, a `Session`
is its connection's host, and `InboundMessageManager` hands what arrives to the server's handlers
through a `MessageDispatcher<Session>`. Of the 155 classes in `ACE.Server/Network` for the
messages that the server sends, 114 build their bytes from a definition (`GameMessage.BuildMessage`,
`GameEventMessage.BuildEvent`), and the others still write their own. "Today's ACE.Server" below
is the server's own packet code before that.

Keep this file current: a change to what it describes changes it in the same commit.

"Retail" is the retail client, decompiled in [acclient-AI-RE]. A retail function named below is in
the file linked after it, which is of the build of September 2013 (11.4186), the one with names.
The last client is 11.6096. [13-client-differences-2013-vs-2015.md] lists what it changed. The
library follows it in the size of a house's table of guests and in the options that are taken when
none are sent (`PlayerOptions.DefaultOptions2`), and it names the two kinds of message that the
last client added. [02-networking.md] has that project's notes on the protocol. There is no retail
server code: what retail servers did is known only from packet captures.

## Both Roles

- Reference `ACE.Networking.csproj` (net10.0). It brings in ACE.Common and ACE.Entity.
- The namespaces follow the folders: `ACE.Networking.Common` (with `.Messages`, `.Packets` and
  `.Connection`), `ACE.Networking.Server` and `ACE.Networking.Client` (with `.Protocol`). Each
  folder of definitions has its own: `ACE.Networking.Common.Messages.GameActions` and the like.
- Log messages go to `ACE.Common.Logging.LogManager.Factory`. The log named `Packets` writes every
  datagram at the debug level, but for the bytes of a login request.

```csharp
// send: a definition, through a connection of either role
connection.Send(new GameMessageCharacterError(CharacterError.LogonServerFull));
connection.SendEvent(playerId, eventNumber, new GameEventPopupString("Welcome"));   // a server
connection.SendAction(actionNumber, new GameActionTalk("hello"));                   // a client

// read: one dispatcher, filled before the first message arrives. Session is the host's own class.
var dispatcher = new MessageDispatcher<Session>();

dispatcher.RegisterAction<GameActionTalk>(
    (Session session, in GameActionTalk talk) => session.Heard.Enqueue(talk.Text));

DispatchResult result = dispatcher.Dispatch(session, message);
```

- A definition is a `readonly record struct` with `Write` and `TryRead`, under `Common/Messages`:
  81 in `GameMessages` (each names its opcode and its queue), 102 in `GameEvents` (server to
  client) and 156 in `GameActions` (client to server). `Structures` holds what they share.
- `Send`, `SendEvent` and `SendAction` write the header too. They write on the stack, and a long
  message into a pooled array. The caller numbers a world session's events and its actions from 1.
  The retail client drops an event whose number it has had.
- `Dispatch` returns `Handled`, `NoHandler` or `Malformed`, and is thread safe. `Register` is not.
  `Register<T>` takes a message, `RegisterEvent<T>` an event and `RegisterAction<T>` an action.
  Each has a form for a kind without a definition: it takes the opcode or the type, and its handler
  gets the bytes after the header.
- `MessageHeader.TryReadOpcode`, `TryReadGameEvent` and `TryReadGameAction` read a header alone.
- `dotnet test Source/ACE.Networking.Tests` needs no other files. Its six capture tests are
  inconclusive without `resources/Logs Unpacked` in a folder above the repository.

## For Servers

### How To Use

```csharp
var options = new NetworkServerOptions { Port = 9000 };   // UDP ports 9000 and 9001

using var server = new NetworkServer(options, endPoint => host);

server.Start();   // SocketException when a port is taken
```

```csharp
sealed class GameHost(MessageDispatcher<Session> dispatcher) : IServerConnectionHost
{
    private readonly ConcurrentDictionary<ServerConnection, Session> sessions = new();

    // The game's clock in seconds. The clients set theirs by it.
    public double ServerTime => Environment.TickCount64 / 1000.0;

    public void OnLoginRequest(ServerConnection connection, in LoginRequestHeader loginRequest)
    {
        // The header's spans are the packet's bytes: copy what is kept.
        var account = WireText.GetString(loginRequest.Account);

        sessions[connection] = new Session { Connection = connection, Account = account };

        // Now, or later from any thread, once the account is checked
        connection.AcceptLogin();
    }

    public void OnConnected(ServerConnection connection) { }

    public void OnMessage(ServerConnection connection, ReadOnlySpan<byte> message)
    {
        dispatcher.Dispatch(sessions[connection], message);
    }

    public void OnEchoRequest(ServerConnection connection, float clientTime) { }

    public void OnClosed(ServerConnection connection, ConnectionCloseReason reason)
    {
        sessions.TryRemove(connection, out _);
    }
}
```

- The server listens on two UDP ports, `Port` and `Port + 1`, with a receive thread for each. A
  third thread updates every connection each 5 ms (`UpdateInterval`). The host calls nothing to
  keep it going.
- `connectionRequested` gives the host for a login from a new address: one host for all, or one
  each. A login is refused when it gives null, and when `MaxConnections` (1024) are in use.
- A refused login gets no answer, unless the server is given a `refusalHost`. That host accepts
  the login and sends the message that says why, both in `OnLoginRequest`. The connection ends
  when the call returns.
- A host's calls come on the library's threads, one at a time for a connection, with the
  connection locked. A host that waits there for another thread that calls into the same
  connection never returns. An exception is logged and costs that packet.
- `OnMessage` gets whole messages, each once, in the order in which the client numbered them. The
  span is valid during the call only: copy it to hand it to another thread.
- `Send` is thread safe. It copies the message, which leaves with the next update, in the order
  queued, and shares packets with the others.
- To turn a login down: `AcceptLogin`, send the message that says why, then `Close`.
- `Close` sends what waits, once, and ends the connection. The client is not told: send the
  message that tells it first.
- `OnClosed` says why a connection ended: `ClosedByServer`, `ClientDisconnected` (it logged off),
  `ClientNetError`, `TimedOut` (silent for `ReceiveTimeout`, 60 s, or for `HandshakeTimeout`, 15 s,
  before it is connected) or `TooMuchHeld` (over a limit).
- `NetworkServerOptions.Connection` holds a connection's intervals, timeouts and limits
  (`ServerConnectionOptions`).
- Counters: on the server `ConnectionCount`, `DatagramsReceived`, `DatagramsDropped`,
  `ConnectionsRefused` and `SendErrors`; on a connection `PacketsSent`, `PacketsResent`,
  `UnacknowledgedPackets`, `ChecksumFailures`, `DuplicatePackets` and `BufferBytes`.
- Without sockets: a `ServerConnection` over an `IServerConnectionTransport`, driven with `OnPacket`
  and `Update`.

### Differences From Retail

Deliberate:

- Every fragment carries the message id 0x80000000, and messages are numbered from 0. Retail
  servers' ids began with the byte 0x03 or 0x83. The id marks a server that is not retail's, as
  today's ACE.Server does. The retail client reads it as an ephemeral message with the ordering
  stamp 0 (`NetBlobIDUtils`, [NetBlobID.c]).
- No server switch, referral or logon server address is sent. Retail moved a client between
  servers with them (`ClientNet::HandleServerSwitch`, `ClientNet::HandleReferral`, [ClientNet.c]).
  ACE runs as one server, and this is not planned.
- Messages are taken only from packets with an encrypted checksum. Retail's code takes them under
  a plain one too (`SharedNet::SplitPacketData`, [ClientNet.c]). Anyone can make a plain checksum,
  and no captured packet with fragments has one.
- The limits of `ServerConnectionOptions` are ACE's own. They bound what a client can make the
  server hold. A packet more than 256 ahead of the last is dropped, where retail's code takes
  0x7FFF (`SharedNet::SeqIDSanityCheck`, [ClientNet.c]).
- Of a client's headers, its time, its flow and a net error are read and dropped, as is the
  command that it sends to port + 1. Nothing uses them yet. So no host hears the retail client
  report that its clock runs fast, which is such a net error (`ClientNet::HandleTimeSynch`,
  [ClientNet.c]).
- A house's guests are written in a table of 128 buckets, as the last client makes it (`HAR::HAR`,
  [13-client-differences-2013-vs-2015.md]). Retail servers sent 128 with guests and 32 without.
  Today's ACE.Server writes 64, the size of the client of 2013. The client takes any size.

Kept from today's ACE.Server:

- No flow is sent. Retail servers sent it. The retail client does nothing with it
  (`ClientNet::ProcessOptionalHeader`, [ClientNet.c]).
- The header's time counts whole seconds, where retail servers counted half seconds. The retail
  client reports the bytes it received each time that time moves
  (`SharedNet::ProcessNewRemoteInterval`, [ClientNet.c]): once a second, not twice.
- The iteration is always 1 (`ServerConnectionOptions.Iteration`). Retail servers used other
  numbers too. The retail client drops a packet whose iteration is not its connection's
  (`ClientNet::VerifyHeader`, [ClientNet.c]). Whether a client that connects again needs a new one
  is not checked.
- A squelch list's characters are written in a table of 32 buckets. Retail servers sent 32 or 128
  (captures, counted 2026-12-16), so these messages are not always retail's byte for byte.

Not fixed yet:

- A login request from the address and port of a connected client is dropped, and counts as heard
  from that client. A client that starts again on the same local port cannot log in until the old
  connection times out, and each request pushes that back.
- A packet with an encrypted checksum that arrives before the connect response is taken. The host
  gets its messages before `OnConnected`.
- A packet that is sent again repeats the time and the acknowledgement that it first carried. The
  retail client sets its clock by every time it gets (`ClientNet::HandleTimeSynch`, [ClientNet.c]),
  so its clock goes back by the packet's age until the next time, at most 20 s later.
- Every refused login that a refusal host answers builds a connection. Nothing limits how many a
  second.
- The server role has not met the retail client.

## For Clients

### How To Use

```csharp
var options = new ClientConnectionOptions { Host = "127.0.0.1", Account = "a", Password = "p" };

await using var connection = new ClientConnection(options);

await connection.ConnectAsync();   // ClientConnectionException when the server does not answer

connection.Send(new GameMessageCharacterEnterWorldRequest());

await foreach (var message in connection.Messages.ReadAllAsync())
    dispatcher.Dispatch(session, message.Data.Span);

ConnectionClosed closed = await connection.Completion;
```

- A connection is one UDP socket, to the server's `Port` (9000) and `Port + 1`. It has no thread of
  its own: it works on the thread pool, from its receive and its timer.
- `ConnectAsync` returns when the server has accepted the connection. Whether the account and the
  password were right arrives afterwards, as a message.
- Messages arrive in `Messages`, a channel without a bound: read it. Or set
  `ClientConnectionOptions.MessageHandler`, which takes each message on the thread that received
  it, with the connection locked and a span that is valid during the call only. It may send, queue
  and log off. An exception is logged and costs that message. With a handler, `Messages` stays
  empty.
- `Send` sends at once. `Queue` and then `Flush` send messages together, as the retail client
  sends those of one frame: they share packets and leave in the retail client's order, which is
  not the order queued.
- `ServerTime` is the server's clock now. It is null until the server's first time arrives.
- `LogOff` tells the server and closes. Disposing does the same. `Completion` then says why the
  connection ended: `LoggedOff`, `LoginTimedOut`, `TimedOut` (140 s of silence),
  `ServerDisconnected` or `ServerError` (both with the server's error ids), or `SocketError`.
- Other options: `ClientVersion` ("1802", and ACE.Server refuses another), `LocalAddress`,
  `LocalPort`, and `SimulatedPacketLoss` for tests. `GetStatistics()` gives the counters.
- Without a socket and a clock: `ClientProtocol` over an `IClientProtocolHost`. It is not thread
  safe. `RetailTiming` holds the retail client's intervals, which the protocol keeps.

### Differences From Retail

Deliberate:

- A server switch, a referral and a logon server address are read and ignored. Retail moves to
  another server on them (`ClientNet::HandleServerSwitch`, `ClientNet::HandleReferral`,
  [ClientNet.c]). ACE never sends them, and this is not planned.
- Nothing is held back. Retail sends what is queued together and holds new packets back while
  `WireRoomLeft` refuses them (`FlowQueue::Empty`, `FlowQueue::TransmitNewPackets`,
  [CFlowQueue.c]). `Send` sends at once, and `Queue` with `Flush` gives the grouping.
- The checksum is checked before anything of the packet is taken. Retail takes the sequence and
  the key first, and asks for a packet that then fails again, with every packet up to it
  (`SharedNet::ProcessNewSeqNum`, `SharedNet::ProcessPacket`, [ClientNet.c]). So a bad packet
  changes nothing here.
- Messages are taken only from packets with an encrypted checksum. Retail takes them under a plain
  one too (`SharedNet::SplitPacketData`, [ClientNet.c]). No captured packet with fragments has
  one.
- Messages are given in the order in which they became whole. Retail acts on an object's game
  events in the order of their numbers (`UIQueueManager::HandleOrderingForBlob`,
  [UIQueueManager.c]). That order is the host's to keep.
- The server's time is given as `ServerTime`. Retail sets the clock of its process by it
  (`ClientNet::HandleTimeSynch`, [ClientNet.c]). A library has no such clock to set.
- A definition reads the layout of the last retail patch and refuses an older one that retail
  still reads, such as those of `SpellBookPage`, `ItemProfile` and `PageData`. The captures hold
  none (read 2026-12-16).

Not done yet:

- The login is by account and password only. Retail also logs in with a ticket and with the
  account alone (`gmClient::InitAuth`, [gmClient.c]). ACE.Server takes the password.
- The account, the password and the version are sent as Latin-1. Retail sends them in its
  system's code page, mostly Windows-1252. A character that Latin-1 lacks, such as the euro sign,
  is sent as a question mark.
- No filter for out-of-date ephemeral fragments (`Indicator::FragIsObsoleteEmphemeral`,
  [CIndicator.c]). It would drop nothing of ACE's: every message has its own number and the stamp 0.
- No report that the client's own clock runs fast. Retail sends a net error when the server's
  times find its clock over 60 s ahead for more than 60 s (`ClientNet::HandleTimeSynch`,
  [ClientNet.c]).
- No definition for the two kinds that the last client added, 0x0317 and 0x0318
  (`CommunicationTransientStringEoR` and `PopupStringEoR`,
  [13-client-differences-2013-vs-2015.md]). Each is one string, comes as a message of its own or
  as a game event, and is shown as the kind without `EoR` is. A handler for a kind without a
  definition takes them. No capture has one, and today's ACE.Server sends neither.

[acclient-AI-RE]: https://github.com/Mag-nus/acclient-AI-RE
[02-networking.md]: https://github.com/Mag-nus/acclient-AI-RE/blob/main/2013-09%2011.4186/docs/02-networking.md
[13-client-differences-2013-vs-2015.md]: https://github.com/Mag-nus/acclient-AI-RE/blob/main/2015-10%2011.6096/docs/13-client-differences-2013-vs-2015.md
[ClientNet.c]: https://github.com/Mag-nus/acclient-AI-RE/blob/main/2013-09%2011.4186/acclient-src/src/PORTAL/clinet/ClientNet.c
[CFlowQueue.c]: https://github.com/Mag-nus/acclient-AI-RE/blob/main/2013-09%2011.4186/acclient-src/src/PORTAL/clinet/CFlowQueue.c
[CIndicator.c]: https://github.com/Mag-nus/acclient-AI-RE/blob/main/2013-09%2011.4186/acclient-src/src/PORTAL/clinet/CIndicator.c
[NetBlobID.c]: https://github.com/Mag-nus/acclient-AI-RE/blob/main/2013-09%2011.4186/acclient-src/src/PORTAL/newnet/NetBlobID.c
[UIQueueManager.c]: https://github.com/Mag-nus/acclient-AI-RE/blob/main/2013-09%2011.4186/acclient-src/src/AC/accui_misc/UIQueueManager.c
[gmClient.c]: https://github.com/Mag-nus/acclient-AI-RE/blob/main/2013-09%2011.4186/acclient-src/src/GAME/acclient/gmClient.c
