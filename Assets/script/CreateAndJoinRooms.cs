using Fusion.Addons.Physics;
using Fusion;
using TMPro;
using UnityEngine;

public class CreateAndJoinRooms : MonoBehaviour
{
    [Header("Inputs")]
    public TMP_InputField createInput;
    public TMP_InputField joinInput;
    public GameObject papel;

    [Header("Rede")]
    // Objeto RAIZ da cena do lobby que tem o NetworkRunner (e o RunnerSimulatePhysics2D).
    // Ele sobrevive à troca de cena; o resto do lobby (UI) é destruído normalmente.
    public NetworkRunner runnerObject;

    private NetworkRunner _runner;

    private NetworkRunner GetOrAddRunner()
    {
        if (_runner == null)
        {
            if (runnerObject != null)
            {
                _runner = runnerObject;
            }
            else
            {
                _runner = gameObject.GetComponent<NetworkRunner>();
                Debug.LogWarning("Crie um objeto raiz só para o NetworkRunner e arraste no campo 'Runner Object'.");
            }

            RunnerSimulatePhysics2D physicsSimulator = _runner.GetComponent<RunnerSimulatePhysics2D>();

            _runner.ProvideInput = true;

            // O runner precisa sobreviver quando a cena do jogo for carregada
            GameObject go = _runner.gameObject;
            go.transform.SetParent(null); // DontDestroyOnLoad exige objeto raiz
            DontDestroyOnLoad(go);

            // Registra o leitor de teclado: sem isso o OnInput nunca é chamado
            InputProvider provider = go.GetComponent<InputProvider>();
            if (provider == null)
            {
                provider = go.AddComponent<InputProvider>();
            }
            _runner.AddCallbacks(provider);
        }
        return _runner;
    }

    // O gerenciador de cena também precisa ficar no objeto que persiste
    private NetworkSceneManagerDefault GetSceneManager()
    {
        NetworkSceneManagerDefault sm = _runner.GetComponent<NetworkSceneManagerDefault>();
        if (sm == null)
        {
            sm = _runner.gameObject.AddComponent<NetworkSceneManagerDefault>();
        }
        return sm;
    }

    // Chamado pelo botão de Criar Sala
    public async void CreateRoom()
    {
        string roomName = createInput.text;
        if (string.IsNullOrEmpty(roomName)) return;

        var runner = GetOrAddRunner();

        await runner.StartGame(new StartGameArgs()
        {
            GameMode = GameMode.Host, // Host cria e gerencia a sala
            SessionName = roomName,
            Scene = SceneRef.FromIndex(1), // Índice da cena do jogo na Build Settings
            SceneManager = GetSceneManager()
        });

        // A cena do lobby pode já ter sido descarregada
        if (papel != null) papel.SetActive(false);
        Debug.Log($"Sala criada: {roomName}");
    }

    // Chamado pelo botão de Entrar na Sala
    public async void JoinRoom()
    {
        string roomName = joinInput.text;
        if (string.IsNullOrEmpty(roomName)) return;

        var runner = GetOrAddRunner();

        // O cliente não escolhe a cena: ele segue a cena do host
        await runner.StartGame(new StartGameArgs()
        {
            GameMode = GameMode.Client, // Entra como cliente na sala existente
            SessionName = roomName,
            SceneManager = GetSceneManager()
        });
        if (papel != null) papel.SetActive(false);

        Debug.Log($"Entrando na sala: {roomName}");
    }
}