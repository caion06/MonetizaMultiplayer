using System;
using System.Collections.Generic;
using Fusion;
using Fusion.Sockets;
using UnityEngine;

// Lê o teclado do jogador LOCAL e envia para o host a cada tick.
// O Player lê esses dados com GetInput() dentro do FixedUpdateNetwork.
public class InputProvider : MonoBehaviour, INetworkRunnerCallbacks
{
    // Troque pelos nomes que você usava no Input Manager
    // (os antigos campos "horizontal", "pulo" e "Atack" do Player)
    private const string eixoHorizontal = "Horizontal";
    private const string botaoPulo = "Jump1";
    private const string botaoTiro = "Fire1";

    public void OnInput(NetworkRunner runner, NetworkInput input)
    {
        var data = new PlayerInputData();

        data.horizontal = Input.GetAxis(eixoHorizontal);
        data.buttons.Set(PlayerButton.Jump, Input.GetButton(botaoPulo));
        data.buttons.Set(PlayerButton.Fire, Input.GetButton(botaoTiro));

        input.Set(data);
    }

    // ---- Callbacks obrigatórios da interface (não usamos) ----
    public void OnPlayerJoined(NetworkRunner runner, PlayerRef player) { }
    public void OnPlayerLeft(NetworkRunner runner, PlayerRef player) { }
    public void OnInputMissing(NetworkRunner runner, PlayerRef player, NetworkInput input) { }
    public void OnShutdown(NetworkRunner runner, ShutdownReason shutdownReason) { }
    public void OnConnectedToServer(NetworkRunner runner) { }
    public void OnDisconnectedFromServer(NetworkRunner runner, NetDisconnectReason reason) { }
    public void OnConnectRequest(NetworkRunner runner, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token) { }
    public void OnConnectFailed(NetworkRunner runner, NetAddress remoteAddress, NetConnectFailedReason reason) { }
    public void OnUserSimulationMessage(NetworkRunner runner, SimulationMessagePtr message) { }
    public void OnSessionListUpdated(NetworkRunner runner, List<SessionInfo> sessionList) { }
    public void OnCustomAuthenticationResponse(NetworkRunner runner, Dictionary<string, object> data) { }
    public void OnHostMigration(NetworkRunner runner, HostMigrationToken hostMigrationToken) { }
    public void OnReliableDataReceived(NetworkRunner runner, PlayerRef player, ReliableKey key, ArraySegment<byte> data) { }
    public void OnReliableDataProgress(NetworkRunner runner, PlayerRef player, ReliableKey key, float progress) { }
    public void OnSceneLoadDone(NetworkRunner runner) { }
    public void OnSceneLoadStart(NetworkRunner runner) { }
    public void OnObjectEnterAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
    public void OnObjectExitAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
}