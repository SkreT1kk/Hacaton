using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Hacaton.Networking;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Multiplayer;

namespace Hacaton.Internet
{
    public sealed class InternetRoom : IDisposable
    {
        public const string Protocol = "hacaton-dots-3";
        private static Task initialization;
        private RelayMatchTransport transport;
        private ISession session;
        private bool disposed;
        public LanMatch Match { get; } = new LanMatch();
        public string Code => session?.Code ?? "";
        public string LastError { get; private set; } = "";
        public string ConnectionFailure => transport != null && !transport.IsOpen && !disposed ? transport.CloseReason : "";
        public static async Task InitializeAsync()
        {
            if (initialization == null || initialization.IsFaulted) initialization = InitializeCore();
            await initialization;
            if (!AuthenticationService.Instance.IsSignedIn) await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }
        private static async Task InitializeCore()
        {
            // Distinct profiles let two running copies on one computer be two players.
            var options = new InitializationOptions().SetProfile("dots" + System.Diagnostics.Process.GetCurrentProcess().Id);
            await UnityServices.InitializeAsync(options);
        }
        public async Task CreateAsync(int size)
        {
            await InitializeAsync(); CheckAlive();
            transport = new RelayMatchTransport(Match, size);
            var options = new SessionOptions
            {
                MaxPlayers = 2, Name = "Точки · " + size + "×" + size,
                SessionProperties = new Dictionary<string, SessionProperty>
                { { "protocol", new SessionProperty(Protocol) }, { "size", new SessionProperty(size.ToString()) } }
            }.WithRelayNetwork().WithNetworkOptions(new NetworkOptions { RelayProtocol = RelayProtocol.DTLS }).WithNetworkHandler(transport);
            await KeepSession(await MultiplayerService.Instance.CreateSessionAsync(options));
        }
        public async Task JoinAsync(string codeOrId, bool byId = false)
        {
            await InitializeAsync(); CheckAlive();
            transport = new RelayMatchTransport(Match, 10);
            var options = new JoinSessionOptions().WithNetworkOptions(new NetworkOptions { RelayProtocol = RelayProtocol.DTLS }).WithNetworkHandler(transport);
            var joined = byId
                ? await MultiplayerService.Instance.JoinSessionByIdAsync(codeOrId, options)
                : await MultiplayerService.Instance.JoinSessionByCodeAsync(codeOrId.Trim().ToUpperInvariant(), options);
            await KeepSession(joined);
        }
        private async Task KeepSession(ISession created)
        {
            if (disposed) { await created.LeaveAsync(); return; }
            session = created;
            session.RemovedFromSession += OnRemoved;
            session.Deleted += OnRemoved;
        }
        private void OnRemoved() { transport?.Close("Комната закрыта создателем."); }
        private void CheckAlive() { if (disposed) throw new OperationCanceledException(); }
        public static async Task<IReadOnlyList<ISessionInfo>> FindAsync()
        {
            await InitializeAsync();
            var result = await MultiplayerService.Instance.QuerySessionsAsync(new QuerySessionsOptions { Count = 100 });
            return result.Sessions.Where(s => s.AvailableSlots > 0 && !s.IsLocked &&
                s.Properties.TryGetValue("protocol", out var p) && p.Value == Protocol).ToArray();
        }
        public void Pump() { transport?.Pump(); }
        public void Dispose()
        {
            if (disposed) return;
            disposed = true; Match.Dispose(); transport?.Dispose();
            if (session != null)
            {
                session.RemovedFromSession -= OnRemoved; session.Deleted -= OnRemoved;
                _ = LeaveQuietly(session); session = null;
            }
        }
        private async Task LeaveQuietly(ISession previous)
        { try { await previous.LeaveAsync(); } catch (Exception e) { LastError = e.Message; } }
        public static string Explain(Exception error)
        {
            if (error is SessionException se)
                return "Не удалось открыть комнату (" + se.Error + "). " + se.Message;
            if (error is RequestFailedException request)
                return "Облачное подключение недоступно (" + request.ErrorCode + "). Проверьте интернет и доступность сетевых служб проекта.";
            return "Не удалось подключиться через интернет. Повторите попытку. " + error.Message;
        }
    }
}


