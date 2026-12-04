using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ConnectToServer : MonoBehaviour
{
    public float atraso = 2f; // tempo que a tela de Loading fica visível

    private IEnumerator Start()
    {
        yield return new WaitForSeconds(atraso);
        SceneManager.LoadScene(4); // Lobby
    }
}